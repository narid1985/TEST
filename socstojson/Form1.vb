Imports System.IO
Imports System.Linq.Expressions
Imports System.Net.Security
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq



Public Class Form1
    Dim conepps As New Npgsql.NpgsqlConnection("server=pcba-server-2;database=mfgprogress;user id=admin;Password=admadm;CommandTimeout=0;pooling=true;")
    Dim connecttesla As New Data.SqlClient.SqlConnection("Data Source=FITS-071,14000;Initial Catalog=dbSMT_swat;User ID=FITS_RW;Password=@Maz0nWr!t3r;pooling=true;Connection Timeout=120;Persist Security Info=False;Persist Security Info=False")

    Private Function DataGridViewToJson(dgv As DataGridView) As String

        Dim records As New JArray()

        For Each row As DataGridViewRow In dgv.Rows

            'ข้ามแถวว่าง
            If row.IsNewRow Then Continue For

            Dim obj As New JObject()

            For Each col As DataGridViewColumn In dgv.Columns
                obj(col.HeaderText) = If(Trim(row.Cells(col.Index).Value), "").ToString()
            Next

            records.Add(obj)
        Next

        Dim root As New JObject()
        root("records") = records

        Return root.ToString(Formatting.Indented)

    End Function
    Private Sub EnsureReadyToShipColumn()
        ' JSON key มาจาก HeaderText ของ DataGridView3 -> แทรกคอลัมน์ soc_ready_to_ship_ts ก่อน soc_ship_date
        For Each c As DataGridViewColumn In DataGridView3.Columns
            If c.HeaderText = "soc_ready_to_ship_ts" Then Exit Sub
        Next
        Dim col As New DataGridViewTextBoxColumn()
        col.Name = "soc_ready_to_ship_ts"
        col.HeaderText = "soc_ready_to_ship_ts"
        DataGridView3.Columns.Insert(6, col)
    End Sub

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        EnsureReadyToShipColumn()
        'firstsent()
        Timer1.Enabled = True
        'Timer2.Enabled = True
        'recordall()

    End Sub
    Private Function IsSameDate(dateStr1 As String, dateStr2 As String) As Boolean
        If String.IsNullOrWhiteSpace(dateStr1) AndAlso String.IsNullOrWhiteSpace(dateStr2) Then
            Return True
        End If
        If String.IsNullOrWhiteSpace(dateStr1) OrElse String.IsNullOrWhiteSpace(dateStr2) Then
            Return False
        End If
        Dim d1 As DateTime, d2 As DateTime
        If DateTime.TryParse(dateStr1.Trim(), d1) AndAlso DateTime.TryParse(dateStr2.Trim(), d2) Then
            Return d1 = d2
        End If
        Return String.Equals(dateStr1.Trim(), dateStr2.Trim(), StringComparison.OrdinalIgnoreCase)
    End Function

    Private Sub LoadSentHistory(sentDict As Dictionary(Of String, Tuple(Of String, String, String, String, String)))
        Dim cacheFile As String = "D:\attach\json\socs_sent_cache.tsv"

        ' 1. Load from local cache TSV file if it exists
        If File.Exists(cacheFile) Then
            Try
                Using sr As New StreamReader(cacheFile)
                    Dim line As String = sr.ReadLine()
                    While line IsNot Nothing
                        If Not String.IsNullOrWhiteSpace(line) Then
                            Dim parts = line.Split(ControlChars.Tab)
                            If parts.Length >= 5 Then
                                Dim sSn = parts(0).Trim()
                                Dim cSn = parts(1).Trim()
                                Dim rTime = parts(2).Trim()
                                Dim wDate = parts(3).Trim()
                                Dim sDate = parts(4).Trim()
                                ' คอลัมน์ที่ 6 (ready to ship) - ไฟล์ cache เก่าจะไม่มี ให้เป็นค่าว่าง
                                Dim rDate = If(parts.Length >= 6, parts(5).Trim(), "")
                                If Not String.IsNullOrEmpty(sSn) Then
                                    sentDict(sSn) = Tuple.Create(cSn, rTime, wDate, sDate, rDate)
                                End If
                            End If
                        End If
                        line = sr.ReadLine()
                    End While
                End Using
            Catch ex As Exception
            End Try
        End If

        ' 2. Load from PostgreSQL table public.socs_sent_history
        Try
            If conepps.State <> ConnectionState.Open Then conepps.Open()
            Dim cmdCreate As New Npgsql.NpgsqlCommand("CREATE TABLE IF NOT EXISTS public.socs_sent_history (" &
                                                     "soc_sn VARCHAR(100) PRIMARY KEY, " &
                                                     "card_sn VARCHAR(100), " &
                                                     "soc_receipt_time VARCHAR(100), " &
                                                     "soc_wip_date VARCHAR(100), " &
                                                     "soc_ship_date VARCHAR(100), " &
                                                     "soc_ready_to_ship_ts VARCHAR(100), " &
                                                     "last_sent_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP);", conepps)
            cmdCreate.ExecuteNonQuery()

            ' เพิ่มคอลัมน์ให้ตารางเดิมที่สร้างไว้แล้ว
            Dim cmdAlter As New Npgsql.NpgsqlCommand("ALTER TABLE public.socs_sent_history ADD COLUMN IF NOT EXISTS soc_ready_to_ship_ts VARCHAR(100);", conepps)
            cmdAlter.ExecuteNonQuery()

            Dim daHistory As New Npgsql.NpgsqlDataAdapter("SELECT soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts FROM public.socs_sent_history", conepps)
            Dim dtHistory As New DataTable()
            daHistory.Fill(dtHistory)
            For Each r As DataRow In dtHistory.Rows
                Dim sSn As String = If(IsDBNull(r("soc_sn")), "", r("soc_sn").ToString().Trim())
                If Not String.IsNullOrEmpty(sSn) Then
                    Dim cSn As String = If(IsDBNull(r("card_sn")), "", r("card_sn").ToString().Trim())
                    Dim rTime As String = If(IsDBNull(r("soc_receipt_time")), "", r("soc_receipt_time").ToString().Trim())
                    Dim wDate As String = If(IsDBNull(r("soc_wip_date")), "", r("soc_wip_date").ToString().Trim())
                    Dim sDate As String = If(IsDBNull(r("soc_ship_date")), "", r("soc_ship_date").ToString().Trim())
                    Dim rDate As String = If(IsDBNull(r("soc_ready_to_ship_ts")), "", r("soc_ready_to_ship_ts").ToString().Trim())
                    sentDict(sSn) = Tuple.Create(cSn, rTime, wDate, sDate, rDate)
                End If
            Next
        Catch ex As Exception
        End Try

        ' 3. If sentDict is still empty (first run), bootstrap from existing JSON files in D:\attach\json
        If sentDict.Count = 0 AndAlso Directory.Exists("D:\attach\json") Then
            Try
                Dim jsonFiles = Directory.GetFiles("D:\attach\json", "socs*.json").OrderBy(Function(f) New FileInfo(f).LastWriteTime).ToList()
                For Each jf In jsonFiles
                    Try
                        Using sr As New StreamReader(jf)
                            Using reader As New JsonTextReader(sr)
                                Dim curSn As String = "", curCard As String = "", curRec As String = "", curWip As String = "", curShip As String = "", curReady As String = ""
                                Dim propName As String = ""
                                While reader.Read()
                                    If reader.TokenType = JsonToken.PropertyName Then
                                        propName = reader.Value.ToString()
                                    ElseIf reader.TokenType = JsonToken.String OrElse reader.TokenType = JsonToken.Date Then
                                        Dim val As String = If(reader.Value IsNot Nothing, reader.Value.ToString().Trim(), "")
                                        Select Case propName
                                            Case "soc_sn" : curSn = val
                                            Case "card_sn" : curCard = val
                                            Case "soc_receipt_time" : curRec = val
                                            Case "soc_wip_date" : curWip = val
                                            Case "soc_ship_date" : curShip = val
                                            Case "soc_ready_to_ship_ts" : curReady = val
                                        End Select
                                    ElseIf reader.TokenType = JsonToken.EndObject Then
                                        If Not String.IsNullOrEmpty(curSn) Then
                                            sentDict(curSn) = Tuple.Create(curCard, curRec, curWip, curShip, curReady)
                                        End If
                                        curSn = "" : curCard = "" : curRec = "" : curWip = "" : curShip = "" : curReady = ""
                                    End If
                                End While
                            End Using
                        End Using
                    Catch exFile As Exception
                    End Try
                Next

                SaveSentHistoryToCache(sentDict)
            Catch exBoot As Exception
            End Try
        End If
    End Sub

    Private Sub SaveSentHistoryToCache(sentDict As Dictionary(Of String, Tuple(Of String, String, String, String, String)))
        Try
            Dim cacheFile As String = "D:\attach\json\socs_sent_cache.tsv"
            Dim jsonDir As String = "D:\attach\json"
            If Not Directory.Exists(jsonDir) Then Directory.CreateDirectory(jsonDir)
            Using sw As New StreamWriter(cacheFile, False)
                For Each kvp In sentDict
                    sw.WriteLine(String.Join(ControlChars.Tab, kvp.Key, kvp.Value.Item1, kvp.Value.Item2, kvp.Value.Item3, kvp.Value.Item4, kvp.Value.Item5))
                Next
            End Using
        Catch ex As Exception
        End Try
    End Sub

    Private Sub SaveSentHistory(recordsToSave As Dictionary(Of String, Tuple(Of String, String, String, String, String, String)), sentDict As Dictionary(Of String, Tuple(Of String, String, String, String, String)))
        ' 1. บันทึกและ Update ข้อมูลล่าสุดลง local cache file เสมอ (ทับไฟล์เดิม ไม่เกิดแถวซ้ำ)
        SaveSentHistoryToCache(sentDict)

        ' 2. Save to PostgreSQL database
        Try
            If conepps.State <> ConnectionState.Open Then conepps.Open()

            Try
                Dim cmdTemp As New Npgsql.NpgsqlCommand("CREATE TEMP TABLE temp_sent_stage (soc_sn VARCHAR(100), card_sn VARCHAR(100), soc_receipt_time VARCHAR(100), soc_wip_date VARCHAR(100), soc_ship_date VARCHAR(100), soc_ready_to_ship_ts VARCHAR(100)) ON COMMIT DROP;", conepps)
                cmdTemp.ExecuteNonQuery()

                Using importer = conepps.BeginBinaryImport("COPY temp_sent_stage (soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts) FROM STDIN (FORMAT BINARY)")
                    For Each kvp In recordsToSave
                        Dim item = kvp.Value
                        importer.StartRow()
                        importer.Write(item.Item1, NpgsqlTypes.NpgsqlDbType.Varchar)
                        importer.Write(item.Item2, NpgsqlTypes.NpgsqlDbType.Varchar)
                        importer.Write(item.Item3, NpgsqlTypes.NpgsqlDbType.Varchar)
                        importer.Write(item.Item4, NpgsqlTypes.NpgsqlDbType.Varchar)
                        importer.Write(item.Item5, NpgsqlTypes.NpgsqlDbType.Varchar)
                        importer.Write(item.Item6, NpgsqlTypes.NpgsqlDbType.Varchar)
                    Next
                    importer.Complete()
                End Using

                Dim upsertSql As String = "INSERT INTO public.socs_sent_history (soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts, last_sent_at) " &
                                          "SELECT soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts, CURRENT_TIMESTAMP FROM temp_sent_stage " &
                                          "ON CONFLICT (soc_sn) DO UPDATE SET " &
                                          "card_sn = EXCLUDED.card_sn, " &
                                          "soc_receipt_time = EXCLUDED.soc_receipt_time, " &
                                          "soc_wip_date = EXCLUDED.soc_wip_date, " &
                                          "soc_ship_date = EXCLUDED.soc_ship_date, " &
                                          "soc_ready_to_ship_ts = EXCLUDED.soc_ready_to_ship_ts, " &
                                          "last_sent_at = CURRENT_TIMESTAMP;"
                Dim cmdMerge As New Npgsql.NpgsqlCommand(upsertSql, conepps)
                cmdMerge.ExecuteNonQuery()
            Catch exTemp As Exception
                Using trans = conepps.BeginTransaction()
                    Using cmdUpsert = conepps.CreateCommand()
                        cmdUpsert.Transaction = trans
                        cmdUpsert.CommandText = "INSERT INTO public.socs_sent_history (soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts, last_sent_at) " &
                                                "VALUES (@soc_sn, @card_sn, @receipt_time, @wip_date, @ship_date, @ready_ts, CURRENT_TIMESTAMP) " &
                                                "ON CONFLICT (soc_sn) DO UPDATE SET " &
                                                "card_sn = EXCLUDED.card_sn, " &
                                                "soc_receipt_time = EXCLUDED.soc_receipt_time, " &
                                                "soc_wip_date = EXCLUDED.soc_wip_date, " &
                                                "soc_ship_date = EXCLUDED.soc_ship_date, " &
                                                "soc_ready_to_ship_ts = EXCLUDED.soc_ready_to_ship_ts, " &
                                                "last_sent_at = CURRENT_TIMESTAMP;"

                        Dim pSoc = cmdUpsert.Parameters.Add("@soc_sn", NpgsqlTypes.NpgsqlDbType.Varchar)
                        Dim pCard = cmdUpsert.Parameters.Add("@card_sn", NpgsqlTypes.NpgsqlDbType.Varchar)
                        Dim pRec = cmdUpsert.Parameters.Add("@receipt_time", NpgsqlTypes.NpgsqlDbType.Varchar)
                        Dim pWip = cmdUpsert.Parameters.Add("@wip_date", NpgsqlTypes.NpgsqlDbType.Varchar)
                        Dim pShip = cmdUpsert.Parameters.Add("@ship_date", NpgsqlTypes.NpgsqlDbType.Varchar)
                        Dim pReady = cmdUpsert.Parameters.Add("@ready_ts", NpgsqlTypes.NpgsqlDbType.Varchar)

                        For Each kvp In recordsToSave
                            Dim item = kvp.Value
                            pSoc.Value = item.Item1
                            pCard.Value = item.Item2
                            pRec.Value = item.Item3
                            pWip.Value = item.Item4
                            pShip.Value = item.Item5
                            pReady.Value = item.Item6
                            cmdUpsert.ExecuteNonQuery()
                        Next
                    End Using
                    trans.Commit()
                End Using
            End Try
        Catch ex As Exception
        End Try
    End Sub

    Sub firstsent()
        DataGridView3.Rows.Clear()
        Dim sentDict As New Dictionary(Of String, Tuple(Of String, String, String, String, String))(StringComparer.OrdinalIgnoreCase)
        LoadSentHistory(sentDict)

        Dim recordsToSave As New Dictionary(Of String, Tuple(Of String, String, String, String, String, String))(StringComparer.OrdinalIgnoreCase)

        If conepps.State <> ConnectionState.Open Then conepps.Open()
        Dim da As New Npgsql.NpgsqlDataAdapter("SELECT sn,* FROM public.socshistory where date_r is not null", conepps)
        Dim dt As New DataTable
        da.Fill(dt)
        DataGridView2.DataSource = dt
        For i As Integer = 0 To DataGridView2.Rows.Count - 2
            Dim curCardSn As String = If(DataGridView2.Rows(i).Cells(0).Value Is Nothing OrElse IsDBNull(DataGridView2.Rows(i).Cells(0).Value), "", DataGridView2.Rows(i).Cells(0).Value.ToString().Trim())
            Dim curAnpaPartNo As String = "ALM14811-CQ-B1-8-C"
            Dim curFactoryPn As String = "SWICPUSAM6111"
            Dim curSocSn As String = If(DataGridView2.Rows(i).Cells(3).Value Is Nothing OrElse IsDBNull(DataGridView2.Rows(i).Cells(3).Value), "", DataGridView2.Rows(i).Cells(3).Value.ToString().Trim())
            Dim curReceiptTime As String = If(DataGridView2.Rows(i).Cells(5).Value Is Nothing OrElse IsDBNull(DataGridView2.Rows(i).Cells(5).Value), "", DataGridView2.Rows(i).Cells(5).Value.ToString().Trim())
            Dim curWipDate As String = If(DataGridView2.Rows(i).Cells(4).Value Is Nothing OrElse IsDBNull(DataGridView2.Rows(i).Cells(4).Value), "", DataGridView2.Rows(i).Cells(4).Value.ToString().Trim())
            Dim curShipDate As String = If(DataGridView2.Rows(i).Cells(9).Value Is Nothing OrElse IsDBNull(DataGridView2.Rows(i).Cells(9).Value), "", DataGridView2.Rows(i).Cells(9).Value.ToString().Trim())
            ' soc_ready_to_ship_ts = วันที่ผ่าน OBA (date_oba) -> ถ้าต้องการใช้ฟิลด์อื่นให้เปลี่ยนชื่อคอลัมน์ตรงนี้
            Dim curReadyTs As String = If(DataGridView2.Rows(i).Cells("date_oba").Value Is Nothing OrElse IsDBNull(DataGridView2.Rows(i).Cells("date_oba").Value), "", DataGridView2.Rows(i).Cells("date_oba").Value.ToString().Trim())

            If Not String.IsNullOrEmpty(curSocSn) Then
                Dim shouldSend As Boolean = False
                If Not sentDict.ContainsKey(curSocSn) Then
                    ' 1. New soc_sn -> Send
                    shouldSend = True
                Else
                    Dim prev = sentDict(curSocSn)
                    Dim prevWip As String = prev.Item3
                    Dim prevShip As String = prev.Item4
                    Dim prevReady As String = prev.Item5

                    ' 2. WIP date updated: previously empty and now filled, OR value changed
                    If String.IsNullOrWhiteSpace(prevWip) AndAlso Not String.IsNullOrWhiteSpace(curWipDate) Then
                        shouldSend = True
                    ElseIf Not String.IsNullOrWhiteSpace(curWipDate) AndAlso Not IsSameDate(prevWip, curWipDate) Then
                        shouldSend = True
                    End If

                    ' 3. Ship date updated: previously empty and now filled, OR value changed
                    If String.IsNullOrWhiteSpace(prevShip) AndAlso Not String.IsNullOrWhiteSpace(curShipDate) Then
                        shouldSend = True
                    ElseIf Not String.IsNullOrWhiteSpace(curShipDate) AndAlso Not IsSameDate(prevShip, curShipDate) Then
                        shouldSend = True
                    End If

                    ' 4. Ready to ship updated: previously empty and now filled, OR value changed
                    If String.IsNullOrWhiteSpace(prevReady) AndAlso Not String.IsNullOrWhiteSpace(curReadyTs) Then
                        shouldSend = True
                    ElseIf Not String.IsNullOrWhiteSpace(curReadyTs) AndAlso Not IsSameDate(prevReady, curReadyTs) Then
                        shouldSend = True
                    End If
                End If

                If shouldSend Then
                    If curSocSn = "L0UV13.Z4_181" Or curSocSn = "L0UU88.Z3_016" Or curSocSn = "L0XU36.Z2_317" Or curSocSn = "L0UW18.Z3_078" Or curSocSn = "L11K10.L5_020" Or curSocSn = "L0YW90.Z3_110" Or curSocSn = "L0UV82.Z2_141" Then
                    Else

                        DataGridView3.Rows.Add(curCardSn, curAnpaPartNo, curFactoryPn, curSocSn, curReceiptTime, curWipDate, curReadyTs, curShipDate)
                        recordsToSave(curSocSn) = Tuple.Create(curSocSn, curCardSn, curReceiptTime, curWipDate, curShipDate, curReadyTs)
                        sentDict(curSocSn) = Tuple.Create(curCardSn, curReceiptTime, curWipDate, curShipDate, curReadyTs)
                    End If

                End If
            End If
        Next

        Dim da1 As New Npgsql.NpgsqlDataAdapter("select * from public.socs_track a,material_lots b where rt in (select lot_number from material_lots) and serial_num not in (select a.serial_num from public.socs_track a, socshistory b where rt in (select lot_number from material_lots) and a.serial_num = b.socs) and a.rt = b.lot_number", conepps)
        Dim dt1 As New DataTable
        da1.Fill(dt1)

        For i As Integer = 0 To dt1.Rows.Count - 1
            Dim curCardSn As String = ""
            Dim curAnpaPartNo As String = If(dt1.Rows(i).Item(5) Is Nothing OrElse IsDBNull(dt1.Rows(i).Item(5)), "", dt1.Rows(i).Item(5).ToString().Trim())
            Dim curFactoryPn As String = "SWICPUSAM6111"
            Dim curSocSn As String = If(dt1.Rows(i).Item(15) Is Nothing OrElse IsDBNull(dt1.Rows(i).Item(15)), "", dt1.Rows(i).Item(15).ToString().Trim())
            Dim curReceiptTime As String = If(dt1.Rows(i).Item(24) Is Nothing OrElse IsDBNull(dt1.Rows(i).Item(24)), "", dt1.Rows(i).Item(24).ToString().Trim())
            Dim curWipDate As String = ""
            Dim curShipDate As String = ""
            Dim curReadyTs As String = ""

            If Not String.IsNullOrEmpty(curSocSn) Then
                Dim shouldSend As Boolean = False
                If Not sentDict.ContainsKey(curSocSn) Then
                    ' 1. New soc_sn -> Send
                    shouldSend = True
                Else
                    Dim prev = sentDict(curSocSn)
                    Dim prevWip As String = prev.Item3
                    Dim prevShip As String = prev.Item4
                    Dim prevReady As String = prev.Item5

                    If String.IsNullOrWhiteSpace(prevWip) AndAlso Not String.IsNullOrWhiteSpace(curWipDate) Then
                        shouldSend = True
                    ElseIf Not String.IsNullOrWhiteSpace(curWipDate) AndAlso Not IsSameDate(prevWip, curWipDate) Then
                        shouldSend = True
                    End If

                    If String.IsNullOrWhiteSpace(prevShip) AndAlso Not String.IsNullOrWhiteSpace(curShipDate) Then
                        shouldSend = True
                    ElseIf Not String.IsNullOrWhiteSpace(curShipDate) AndAlso Not IsSameDate(prevShip, curShipDate) Then
                        shouldSend = True
                    End If

                    ' 4. Ready to ship updated: previously empty and now filled, OR value changed
                    If String.IsNullOrWhiteSpace(prevReady) AndAlso Not String.IsNullOrWhiteSpace(curReadyTs) Then
                        shouldSend = True
                    ElseIf Not String.IsNullOrWhiteSpace(curReadyTs) AndAlso Not IsSameDate(prevReady, curReadyTs) Then
                        shouldSend = True
                    End If
                End If

                If shouldSend Then
                    DataGridView3.Rows.Add(curCardSn, curAnpaPartNo, curFactoryPn, curSocSn, curReceiptTime, curWipDate, curReadyTs, curShipDate)
                    recordsToSave(curSocSn) = Tuple.Create(curSocSn, curCardSn, curReceiptTime, curWipDate, curShipDate, curReadyTs)
                    sentDict(curSocSn) = Tuple.Create(curCardSn, curReceiptTime, curWipDate, curShipDate, curReadyTs)
                End If
            End If

        Next

        If recordsToSave.Count > 0 Then
            Dim a As String = DataGridViewToJson(DataGridView3)
            Dim jsonDir As String = "D:\attach\json"
            If Not Directory.Exists(jsonDir) Then Directory.CreateDirectory(jsonDir)
            IO.File.WriteAllText(Path.Combine(jsonDir, "socs_" & Now.ToString("yyyyMMddHHmmss") & ".json"), a)
            SaveSentHistory(recordsToSave, sentDict)
        End If

        conepps.Close()
    End Sub

    Sub recordall()
        Try
            Timer2.Enabled = False
            DataGridView3.Rows.Clear()
            DataGridView4.Rows.Clear()
            If connecttesla.State = ConnectionState.Closed Then connecttesla.Open()
            Dim dat As New SqlClient.SqlDataAdapter("select *,(select max(date_time) from event with (nolock) where serial_no = at.serial_no and operation = '383'),(select max(date_time) from event with (nolock) where serial_no = at.serial_no and operation = '1451') from attribute at with (nolock) where attribute_code = '999021272' order by (select max(date_time) from event with (nolock) where serial_no = at.serial_no and operation = '1451') asc ", connecttesla)
            Dim dtt As New DataTable
            Dim ss As New BindingSource
            dat.SelectCommand.CommandTimeout = 0
            dat.Fill(dtt)

            connecttesla.Close()
            If conepps.State <> ConnectionState.Open Then conepps.Open()
            Dim da1 As New Npgsql.NpgsqlDataAdapter("SELECT sn,* FROM public.socshistory ORDER BY date_t asc ", conepps)
            Dim dt1 As New DataTable
            da1.Fill(dt1)
            DataGridView2.DataSource = dt1
            ss.DataSource = dt1

            Dim existingSn As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each r As DataRow In dt1.Rows
                If Not IsDBNull(r(0)) AndAlso r(0) IsNot Nothing Then
                    existingSn.Add(r(0).ToString().Trim())
                End If
            Next

            Dim fits1 As New FITSDLL.clsDB
            fits1.fn_InitDB("*", "111", "3.0", "dbsmt_common", "dbsmt_swat")
            For i As Integer = 0 To dtt.Rows.Count - 1
                Dim snVal As String = If(IsDBNull(dtt.Rows(i)(0)) OrElse dtt.Rows(i)(0) Is Nothing, "", dtt.Rows(i)(0).ToString().Trim())
                If existingSn.Contains(snVal) Then

                Else
                    Dim wo As String = fits1.fn_Query("*", "329", "3.0", dtt.Rows(i)(0), "workorder")
                    Dim st As String = "insert into socshistory(sn,socs,date_t,workorder) values ('" & dtt.Rows(i)(0) & "','" & dtt.Rows(i)(4) & "','" & dtt.Rows(i)(6) & "','" & wo & "')"
                    If conepps.State <> ConnectionState.Open Then conepps.Open()
                    Dim cmdcheck As New Npgsql.NpgsqlCommand(st, conepps)
                    Try
                        cmdcheck.ExecuteNonQuery()
                        existingSn.Add(snVal)
                    Catch ex As Exception

                    End Try
                End If
            Next

            Dim stt As String = "update socshistory a set date_r = b.receive_date from material_lots b where b.lot_number = (select rt from socs_track where a.socs = serial_num ) and a.date_r is null"
            If conepps.State <> ConnectionState.Open Then conepps.Open()
            Dim cmdcheck1 As New Npgsql.NpgsqlCommand(stt, conepps)
            Try
                cmdcheck1.ExecuteNonQuery()
            Catch ex As Exception

            End Try

            If conepps.State <> ConnectionState.Open Then conepps.Open()
            Dim da11 As New Npgsql.NpgsqlDataAdapter("SELECT sn,* FROM public.socshistory where date_test is null and date_t is not null", conepps)
            Dim dt11 As New DataTable
            da11.Fill(dt11)
            Dim fits As New FITSDLL.clsDB
            fits.fn_InitDB("*", "111", "3.0", "dbsmt_common", "dbsmt_swat")
            For i As Integer = 0 To dt11.Rows.Count - 1
                Dim timecheck As String = fits.fn_Query("*", "329", "3.0", dt11.Rows(i)(0), "date_time")
                If timecheck <> "-" Then
                    Dim stt1 As String = "update socshistory a set date_test = '" & timecheck & "' where sn = '" & dt11.Rows(i)(0) & "'"

                    Dim cmdcheck11 As New Npgsql.NpgsqlCommand(stt1, conepps)
                    Try
                        cmdcheck11.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                End If
            Next
            da11 = New Npgsql.NpgsqlDataAdapter("SELECT sn,* FROM public.socshistory where date_pack is null and date_test is not null", conepps)
            dt11 = New DataTable
            da11.Fill(dt11)

            For i As Integer = 0 To dt11.Rows.Count - 1
                Dim timecheck As String = fits.fn_Query("*", "3821", "3.0", dt11.Rows(i)(0), "date_time")
                If timecheck <> "-" Then
                    Dim stt1 As String = "update socshistory a set date_pack = '" & timecheck & "' where sn = '" & dt11.Rows(i)(0) & "'"

                    Dim cmdcheck11 As New Npgsql.NpgsqlCommand(stt1, conepps)
                    Try
                        cmdcheck11.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                End If
            Next
            da11 = New Npgsql.NpgsqlDataAdapter("SELECT sn,* FROM public.socshistory where date_oba is null and date_pack is not null", conepps)
            dt11 = New DataTable
            da11.Fill(dt11)

            For i As Integer = 0 To dt11.Rows.Count - 1
                Dim timecheck As String = fits.fn_Query("*", "3781", "3.0", dt11.Rows(i)(0), "date_time")
                If timecheck <> "-" Then
                    Dim stt1 As String = "update socshistory a set date_oba = '" & timecheck & "' where sn = '" & dt11.Rows(i)(0) & "'"

                    Dim cmdcheck11 As New Npgsql.NpgsqlCommand(stt1, conepps)
                    Try
                        cmdcheck11.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                End If
            Next
            da11 = New Npgsql.NpgsqlDataAdapter("SELECT sn,* FROM public.socshistory where date_ship is null and date_oba is not null", conepps)
            dt11 = New DataTable
            da11.Fill(dt11)

            For i As Integer = 0 To dt11.Rows.Count - 1
                Dim timecheck As String = fits.fn_Query("*", "383", "3.0", dt11.Rows(i)(0), "date_time")
                If timecheck <> "-" Then
                    Dim stt1 As String = "update socshistory a set date_ship = '" & timecheck & "' where sn = '" & dt11.Rows(i)(0) & "'"

                    Dim cmdcheck11 As New Npgsql.NpgsqlCommand(stt1, conepps)
                    Try
                        cmdcheck11.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                End If
                Dim timecheck1 As String = fits.fn_Query("*", "383", "3.0", dt11.Rows(i)(0), "Invoice")
                If timecheck1 <> "-" And timecheck1 <> "" Then
                    Dim stt111 As String = "update socshistory a set inv = '" & timecheck1 & "' where sn = '" & dt11.Rows(i)(0) & "'"

                    Dim cmdcheck1111 As New Npgsql.NpgsqlCommand(stt111, conepps)
                    Try
                        cmdcheck1111.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                End If
            Next
            conepps.Close()
            If conepps.State <> ConnectionState.Open Then conepps.Open()
            Dim da111 As New Npgsql.NpgsqlDataAdapter("SELECT id,initial_quantity FROM public.material_lots", conepps)
            Dim dt111 As New DataTable
            da111.Fill(dt111)
            For i As Integer = 0 To dt111.Rows.Count - 1
                DataGridView4.Rows.Add(dt111.Rows(i)(0), dt111.Rows(i)(1))
            Next
            da111 = New Npgsql.NpgsqlDataAdapter("select count(sn),c.id from socshistory a,socs_track b , material_lots  c where a.socs = b.serial_num and b.rt = c.lot_number and date_test is null group by c.id", conepps)
            dt111 = New DataTable
            da111.Fill(dt111)
            For i As Integer = 0 To dt111.Rows.Count - 1
                For ii As Integer = 0 To DataGridView4.Rows.Count - 2
                    If DataGridView4.Rows(ii).Cells(0).Value = dt111.Rows(i)(1) Then
                        DataGridView4.Rows(ii).Cells(2).Value = dt111.Rows(i)(0)
                    End If
                Next

            Next
            da111 = New Npgsql.NpgsqlDataAdapter("select count(sn),c.id from socshistory a,socs_track b , material_lots  c where a.socs = b.serial_num and b.rt = c.lot_number and date_test is not null and date_pack is null group by c.id", conepps)
            dt111 = New DataTable
            da111.Fill(dt111)
            For i As Integer = 0 To dt111.Rows.Count - 1
                For ii As Integer = 0 To DataGridView4.Rows.Count - 2
                    If DataGridView4.Rows(ii).Cells(0).Value = dt111.Rows(i)(1) Then
                        DataGridView4.Rows(ii).Cells(3).Value = dt111.Rows(i)(0)
                    End If
                Next

            Next
            da111 = New Npgsql.NpgsqlDataAdapter("select count(sn),c.id from socshistory a,socs_track b , material_lots  c where a.socs = b.serial_num and b.rt = c.lot_number and date_test is not null and date_pack is not null and date_oba is null group by c.id", conepps)
            dt111 = New DataTable
            da111.Fill(dt111)
            For i As Integer = 0 To dt111.Rows.Count - 1
                For ii As Integer = 0 To DataGridView4.Rows.Count - 2
                    If DataGridView4.Rows(ii).Cells(0).Value = dt111.Rows(i)(1) Then
                        DataGridView4.Rows(ii).Cells(4).Value = dt111.Rows(i)(0)
                    End If
                Next
            Next
            da111 = New Npgsql.NpgsqlDataAdapter("select count(sn),c.id from socshistory a,socs_track b , material_lots  c where a.socs = b.serial_num and b.rt = c.lot_number and date_test is not null and date_pack is not null and date_oba is not null and date_ship is null group by c.id", conepps)
            dt111 = New DataTable
            da111.Fill(dt111)
            For i As Integer = 0 To dt111.Rows.Count - 1
                For ii As Integer = 0 To DataGridView4.Rows.Count - 2
                    If DataGridView4.Rows(ii).Cells(0).Value = dt111.Rows(i)(1) Then
                        DataGridView4.Rows(ii).Cells(5).Value = dt111.Rows(i)(0)
                    End If
                Next
            Next
            da111 = New Npgsql.NpgsqlDataAdapter("select count(sn),c.id from socshistory a,socs_track b , material_lots  c where a.socs = b.serial_num and b.rt = c.lot_number and date_test is not null and date_pack is not null and date_oba is not null and date_ship is not null group by c.id", conepps)
            dt111 = New DataTable
            da111.Fill(dt111)
            For i As Integer = 0 To dt111.Rows.Count - 1
                For ii As Integer = 0 To DataGridView4.Rows.Count - 2
                    If DataGridView4.Rows(ii).Cells(0).Value = dt111.Rows(i)(1) Then
                        DataGridView4.Rows(ii).Cells(6).Value = dt111.Rows(i)(0)
                    End If
                Next
            Next
            For i As Integer = 0 To DataGridView4.Rows.Count - 2

                DataGridView4.Rows(i).Cells(1).Value = DataGridView4.Rows(i).Cells(1).Value - DataGridView4.Rows(i).Cells(2).Value - DataGridView4.Rows(i).Cells(3).Value - DataGridView4.Rows(i).Cells(4).Value - DataGridView4.Rows(i).Cells(5).Value - DataGridView4.Rows(i).Cells(6).Value


            Next
            Dim stt11 As String = "delete from lot_balances"

            Dim cmdcheck111 As New Npgsql.NpgsqlCommand(stt11, conepps)
            Try
                cmdcheck111.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            For i As Integer = 0 To DataGridView4.Rows.Count - 2
                stt11 = "insert into lot_balances(lot_id,status_code,quantity) values ('" & DataGridView4.Rows(i).Cells(0).Value & "','RECEIVED','" & DataGridView4.Rows(i).Cells(1).Value & "')"
                cmdcheck111 = New Npgsql.NpgsqlCommand(stt11, conepps)
                Try
                    cmdcheck111.ExecuteNonQuery()
                Catch ex As Exception

                End Try
                stt11 = "insert into lot_balances(lot_id,status_code,quantity) values ('" & DataGridView4.Rows(i).Cells(0).Value & "','PRODUCTION','" & DataGridView4.Rows(i).Cells(2).Value & "')"
                cmdcheck111 = New Npgsql.NpgsqlCommand(stt11, conepps)
                Try
                    cmdcheck111.ExecuteNonQuery()
                Catch ex As Exception

                End Try
                stt11 = "insert into lot_balances(lot_id,status_code,quantity) values ('" & DataGridView4.Rows(i).Cells(0).Value & "','TEST','" & DataGridView4.Rows(i).Cells(3).Value & "')"
                cmdcheck111 = New Npgsql.NpgsqlCommand(stt11, conepps)
                Try
                    cmdcheck111.ExecuteNonQuery()
                Catch ex As Exception

                End Try
                stt11 = "insert into lot_balances(lot_id,status_code,quantity) values ('" & DataGridView4.Rows(i).Cells(0).Value & "','PACK','" & DataGridView4.Rows(i).Cells(4).Value & "')"
                cmdcheck111 = New Npgsql.NpgsqlCommand(stt11, conepps)
                Try
                    cmdcheck111.ExecuteNonQuery()
                Catch ex As Exception

                End Try
                stt11 = "insert into lot_balances(lot_id,status_code,quantity) values ('" & DataGridView4.Rows(i).Cells(0).Value & "','OBA','" & DataGridView4.Rows(i).Cells(5).Value & "')"
                cmdcheck111 = New Npgsql.NpgsqlCommand(stt11, conepps)
                Try
                    cmdcheck111.ExecuteNonQuery()
                Catch ex As Exception

                End Try
                stt11 = "insert into lot_balances(lot_id,status_code,quantity) values ('" & DataGridView4.Rows(i).Cells(0).Value & "','SHIPPING','" & DataGridView4.Rows(i).Cells(6).Value & "')"
                cmdcheck111 = New Npgsql.NpgsqlCommand(stt11, conepps)
                Try
                    cmdcheck111.ExecuteNonQuery()
                Catch ex As Exception

                End Try
            Next
            'select distinct b.id,a.inv,count(a.inv),max(a.date_ship) from socshistory a , material_lots b   where date_r is  not null and inv is not null and b.lot_number in (select rt from socs_track where serial_num = a.socs  ) and a.inv not in (select distinct do_number from shipments )  group by b.id, inv

            da111 = New Npgsql.NpgsqlDataAdapter("select distinct b.id,a.inv,count(a.inv),max(a.date_ship) from socshistory a , material_lots b   where date_r is  not null and inv is not null and b.lot_number in (select rt from socs_track where serial_num = a.socs  ) and a.inv not in (select distinct do_number from shipments )  group by b.id, inv", conepps)
            dt111 = New DataTable
            da111.Fill(dt111)
            For i As Integer = 0 To dt111.Rows.Count - 1
                stt11 = "insert into shipments(lot_id,customer_name,ship_date,quantity,do_number) values ('" & dt111.Rows(i)(0) & "','AWS','" & dt111.Rows(i)(3) & "','" & dt111.Rows(i)(2) & "','" & dt111.Rows(i)(1) & "')"
                cmdcheck111 = New Npgsql.NpgsqlCommand(stt11, conepps)
                Try
                    cmdcheck111.ExecuteNonQuery()
                Catch ex As Exception

                End Try
            Next
            Dim stockinsert As String = "INSERT INTO public.serialized_items(material_serial,current_status) select serial_num,'Supplier Shipping' from socs_track where serial_num not in (select material_serial from serialized_items )"
            Dim cmdinsert As New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set product_serial = b.sn from socshistory b where b.socs = a.material_serial and a.product_serial is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set receive_date = b.date_r FROM public.socshistory b where b.socs = a.material_serial and a.product_serial is not null and a.receive_date is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set production_date = b.date_t FROM public.socshistory b where b.socs = a.material_serial and a.product_serial is not null and a.production_date is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set test_date = b.date_test FROM public.socshistory  b where b.socs = a.material_serial and a.product_serial is not null and a.test_date is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set pack_date = b.date_pack FROM public.socshistory b where b.socs = a.material_serial and a.product_serial is not null and a.pack_date is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set oba_date = b.date_oba FROM public.socshistory b where b.socs = a.material_serial and a. product_serial is not null and a.oba_date is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set shipment_date = b.date_ship FROM public.socshistory b where b.socs = a.material_serial and a.product_serial is not null and a.shipment_date is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update serialized_items a set invoice_number = b.inv FROM public.socshistory b where b.socs = a.material_serial and a.product_serial is not null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try

            Dim dawo = New Npgsql.NpgsqlDataAdapter("SELECT distinct workorder FROM public.socshistory where workorder is not null", conepps)
            Dim dtwo As New DataTable
            dawo.Fill(dtwo)

            Dim dawo1 = New Npgsql.NpgsqlDataAdapter("SELECT * FROM work_orders", conepps)
            Dim dtwo1 As New DataTable
            dawo1.Fill(dtwo1)

            If connecttesla.State = ConnectionState.Closed Then connecttesla.Open()
            For i As Integer = 0 To dtwo.Rows.Count - 1
                Dim dafwo As New SqlClient.SqlDataAdapter("select Wip_Entity_Name,Top_Part_Number,open_qty, wip_status,Wip_Entity_date from wip_bom with (nolock) where Wip_Entity_Name = '" & dtwo.Rows(i)(0) & "' ", connecttesla)
                Dim dtfwo As New DataTable
                dafwo.SelectCommand.CommandTimeout = 120
                dafwo.Fill(dtfwo)

                Dim check = 0
                For ii As Integer = 0 To dtwo1.Rows.Count - 1
                    If dtwo1.Rows(ii)("wo_number") = dtwo.Rows(i)(0) Then
                        check = 1
                        Exit For
                    End If
                Next

                If check = 1 Then
                    Try
                        stockinsert = "update work_orders  set quantity = '" & dtfwo.Rows(0)(2) & "' , status = '" & dtfwo.Rows(0)(3) & "' where wo_number = '" & dtwo.Rows(i)(0) & "'"
                        cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)

                        cmdinsert.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                Else
                    Try
                        stockinsert = "insert into work_orders(wo_number,product_name,quantity,status,created_at) values ('" & dtwo.Rows(i)(0) & "' , '" & dtfwo.Rows(0)(1) & "' , '" & dtfwo.Rows(0)(2) & "','" & dtfwo.Rows(0)(3) & "', '" & dtfwo.Rows(0)(4) & "') "
                        cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)

                        cmdinsert.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                End If
            Next
            connecttesla.Close()


            stockinsert = "update serialized_items c set lot_id = b.id , receive_date = b.receive_date, current_status = 'RECEIVED' from socs_track a,material_lots b where a.rt = b.lot_number and a.serial_num = c.material_serial and c.lot_id is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            stockinsert = "update public.serialized_items a set  work_order_id = c.id from  socshistory b , work_orders c where product_serial is not null and a.product_serial = b.sn and b.workorder = c.wo_number and a.work_order_id is null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try

            Dim dam As New Npgsql.NpgsqlDataAdapter("select distinct b.id,c.id,count(sn),min(b.created_at) from socshistory a , work_orders b,material_lots c , socs_track d where a.workorder = b.wo_number and a.socs = d.serial_num and d.rt = c.lot_number group by b.id , c.id , b.created_at ", conepps)
            Dim dtm As New DataTable
            dam.Fill(dtm)
            Dim dam1 As New Npgsql.NpgsqlDataAdapter("select work_order_id,lot_id,quantity from work_order_materials", conepps)
            Dim dtm1 As New DataTable
            dam1.Fill(dtm1)
            stockinsert = "update serialized_items a set current_status = case
when receive_date is null then 'Supplier Ship'
when invoice_number is not null then 'SHIPPING'
when receive_date is not null and production_date is null then 'RECEIVED'
when receive_date is not null and production_date is not null and test_date is null then 'PRODUCTION'
when receive_date is not null and production_date is not null and test_date is not null and pack_date is null then 'TEST'
when receive_date is not null and production_date is not null and test_date is not null and pack_date is not null and oba_date is null  then 'PACK'
when receive_date is not null and production_date is not null and test_date is not null and pack_date is not null and oba_date is  not null and shipment_date is null  then 'OBA'
when receive_date is not null and production_date is not null and test_date is not null and pack_date is not null and oba_date is  not null and shipment_date is  not null then 'OBA'

end
where product_serial is not null"
            cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
            Try
                cmdinsert.ExecuteNonQuery()
            Catch ex As Exception

            End Try
            For i As Integer = 0 To dtm.Rows.Count - 1
                Dim check1 As String = 0
                For ii As Integer = 0 To dtm1.Rows.Count - 1
                    If dtm.Rows(i)(0) = dtm1.Rows(ii)(0) And dtm.Rows(i)(1) = dtm1.Rows(ii)(1) Then
                        check1 = 1
                        Exit For
                    End If


                Next
                If check1 = 1 Then
                    stockinsert = "update work_order_materials  set quantity = '" & dtm.Rows(i)(2) & "' where  work_order_id = '" & dtm.Rows(i)(0) & "' and lot_id = '" & dtm.Rows(i)(1) & "'"
                    cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
                    Try
                        cmdinsert.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                Else
                    stockinsert = "insert into work_order_materials (work_order_id,lot_id,quantity,issued_at,issued_by) values ('" & dtm.Rows(i)(0) & "','" & dtm.Rows(i)(1) & "','" & dtm.Rows(i)(2) & "','" & dtm.Rows(i)(3) & "','AUTO')"
                    cmdinsert = New Npgsql.NpgsqlCommand(stockinsert, conepps)
                    Try
                        cmdinsert.ExecuteNonQuery()
                    Catch ex As Exception

                    End Try
                End If
            Next

            conepps.Close()
        Catch ex As Exception
            Timer2.Enabled = True
            Try
                Dim FILE_NAME As String = "D:\lock.txt"
                Dim objWriter As New System.IO.StreamWriter(FILE_NAME, True)
                objWriter.WriteLine(ex.ToString & Environment.NewLine)
                objWriter.Close()
            Catch exx As Exception

            End Try

        End Try

        Timer2.Enabled = True
    End Sub
    Sub man()
        Dim data As New DataTable
        data.Columns.Add("1")
        data.Columns.Add("2")
        For Each line As String In IO.File.ReadLines("D:\U16_3.csv")
            Dim a As Array = Split(line, ",")
            data.Rows.Add(a(0), a(1))
        Next
        Dim fits As New FITSDLL.clsDB
        fits.fn_InitDB("*", "1451", "3.0", "dbsmt_common", "dbsmt_swat")

        For i As Integer = 0 To data.Rows.Count - 1
            Dim c As String = fits.fn_Query("*", "1451", "3.0", data.Rows(i)(0), "Socs")
            If c = "-" Then
                fits.fn_Log("*", "1451", "3.0", "FITSDLLoption,PCBA S/N,SOCs", "update," & data.Rows(i)(0) & "," & data.Rows(i)(1) & "", ",")

            End If
        Next

    End Sub
    Sub exportjson()
        If conepps.State <> ConnectionState.Open Then conepps.Open()
        Dim da As New Npgsql.NpgsqlDataAdapter("select * from public.socs_track a, socshistory b  where rt in (select lot_number from material_lots ) and a.serial_num = b.socs", conepps)
        Dim dt As New DataTable
        da.Fill(dt)
        DataGridView1.DataSource = dt

        If connecttesla.State = ConnectionState.Closed Then connecttesla.Open()
        Dim dat As New SqlClient.SqlDataAdapter("select *,(select max(date_time) from event where serial_no = at.serial_no and operation = '383'),(select max(date_time) from event where serial_no = at.serial_no and operation = '1451') from attribute at where attribute_code = '999021272' ", connecttesla)
        Dim dtt As New DataTable
        Dim s As New BindingSource
        dat.Fill(dtt)
        DataGridView2.DataSource = dtt
        s.DataSource = dtt
        connecttesla.Close()
        Dim da1 As New Npgsql.NpgsqlDataAdapter("select * from public.socs_track a,material_lots b  where rt in (select lot_number from material_lots ) and serial_num not in (select a.serial_num from public.socs_track a, socshistory b  where rt in (select lot_number from material_lots ) and a.serial_num = b.socs) and a.rt = b.lot_number", conepps)
        Dim dt1 As New DataTable
        da1.Fill(dt1)
        conepps.Close()

        For i As Integer = 0 To DataGridView1.Rows.Count - 2
            s.Filter = "serial_no = '" & DataGridView1.Rows(i).Cells(22).Value & "'"
            If DataGridView2.Rows(0).Cells(5) Is DBNull.Value Then
                DataGridView2.Rows(0).Cells(5).Value = ""
            End If

            DataGridView3.Rows.Add(DataGridView1.Rows(i).Cells(22).Value, DataGridView1.Rows(i).Cells(5).Value, "SWICPUSAM6111", DataGridView1.Rows(i).Cells(15).Value, DataGridView1.Rows(i).Cells(25).Value, DataGridView2.Rows(0).Cells(6).Value, DataGridView1.Rows(i).Cells("date_oba").Value, DataGridView2.Rows(0).Cells(5).Value)
        Next

        For i As Integer = 0 To dt1.Rows.Count - 1
            DataGridView3.Rows.Add("", dt1.Rows(i).Item(5), "SWICPUSAM6111", dt1.Rows(i).Item(15), dt1.Rows(i).Item(24), "", "", "")

        Next

        Dim a As String = DataGridViewToJson(DataGridView3)
        IO.File.WriteAllText("D:\attach\json\socs.json", a)
    End Sub


    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Timer1.Enabled = False
        Dim dt As New DataTable
        dt.Columns.Add("path1")
        dt.Columns.Add("path2")
        Dim DirectoryInfo As New DirectoryInfo("D:\attach")
        Dim files As FileInfo() = DirectoryInfo.GetFiles("*.CSV")
        dt.Rows.Clear()
        Dim array As FileInfo() = files
        For Each file In array
            dt.Rows.Add(file.Name, file.FullName)
        Next
        Dim a As Integer = 0
        If dt.Rows.Count > 0 Then
            For Each line As String In IO.File.ReadLines(dt.Rows(0).Item(1))
                a = a + 1
                If a >= 2 Then
                    line = line.Replace("Fabrinet Co.,", "Fabrinet Co.")
                    line = line.Replace("""", "")
                    Dim ar As Array = Split(line, ",")
                    If ar.Length < 19 Then
                        Dim st As String = "INSERT INTO public.socs_track(dn_no, total_qty, ship_date, ship_to_code, ship_to, target_device, target_cust_lot, supplier_lot, date_code, qty, bin_code, ccl_form_no, inner_box_no, outer_box_no, pallet_num, serial_num, bake_date, supplier_name)
values ('" & ar(0) & "','" & ar(1) & "','" & ar(2) & "','" & ar(3) & "','" & ar(4) & "','" & ar(5) & "','" & ar(6) & "','" & ar(7) & "','" & ar(8) & "','" & ar(9) & "','" & ar(10) & "','" & ar(11) & "','" & ar(12) & "','" & ar(13) & "','" & ar(14) & "','" & ar(15) & "','" & ar(16) & "','" & ar(17) & "')"
                        If conepps.State <> ConnectionState.Open Then conepps.Open()
                        Dim cmdcheck As New Npgsql.NpgsqlCommand(st, conepps)
                        cmdcheck.ExecuteNonQuery()
                    Else
                        Dim st As String = "INSERT INTO public.socs_track(dn_no, total_qty, ship_date, ship_to_code, ship_to, target_device, target_cust_lot, supplier_lot, date_code, qty, bin_code, ccl_form_no, inner_box_no, outer_box_no, pallet_num, serial_num, bake_date, supplier_name, coo)
values ('" & ar(0) & "','" & ar(1) & "','" & ar(2) & "','" & ar(3) & "','" & ar(4) & "','" & ar(5) & "','" & ar(6) & "','" & ar(7) & "','" & ar(8) & "','" & ar(9) & "','" & ar(10) & "','" & ar(11) & "','" & ar(12) & "','" & ar(13) & "','" & ar(14) & "','" & ar(15) & "','" & ar(16) & "','" & ar(17) & "','" & ar(18) & "')"
                        If conepps.State <> ConnectionState.Open Then conepps.Open()
                        Dim cmdcheck As New Npgsql.NpgsqlCommand(st, conepps)
                        cmdcheck.ExecuteNonQuery()
                    End If

                End If
            Next
            conepps.Close()
            File.Copy(dt.Rows(0).Item(1), "D:\attach\back\" & dt.Rows(0).Item(0))
            File.Delete(dt.Rows(0).Item(1))
        End If
        Timer1.Enabled = True
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click

        Dim a As String = DataGridViewToJson(DataGridView3)
        IO.File.WriteAllText("D:\attach\json\socs.json", a)
    End Sub

    Private Sub Timer2_Tick(sender As Object, e As EventArgs) Handles Timer2.Tick
        Timer2.Enabled = False
        recordall()
        Timer2.Enabled = True

    End Sub

    Private Sub Timer3_Tick(sender As Object, e As EventArgs) Handles Timer3.Tick
        'firstsent()
    End Sub
End Class
