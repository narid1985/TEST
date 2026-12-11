Imports System.IO
Imports Newtonsoft.Json

Public Class FormUpdateReady
    ' Default values matching Form1.vb
    Private Const DefaultConnStr As String = "server=pcba-server-2;database=mfgprogress;user id=admin;Password=admadm;CommandTimeout=0;pooling=true;"
    Private Const DefaultCacheFile As String = "D:\attach\json\socs_sent_cache.tsv"

    ' Key: soc_sn -> Value: (card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts)
    Private _sentDict As New Dictionary(Of String, Tuple(Of String, String, String, String, String))(StringComparer.OrdinalIgnoreCase)

    ' Key: soc_sn -> Value: (soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, new_ready_to_ship_ts)
    Private _pendingUpdates As New Dictionary(Of String, Tuple(Of String, String, String, String, String, String))(StringComparer.OrdinalIgnoreCase)

    Private Sub FormUpdateReady_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        txtConnStr.Text = DefaultConnStr
        txtCacheFile.Text = DefaultCacheFile
    End Sub

    Private Sub Log(msg As String)
        txtLog.AppendText("[" & DateTime.Now.ToString("HH:mm:ss") & "] " & msg & Environment.NewLine)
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

    ''' <summary>
    ''' โหลดประวัติที่เคยส่งแล้วแบบ Read-only (TSV cache -> PostgreSQL -> Bootstrap จากไฟล์ JSON ถ้าว่าง)
    ''' ตรงตามลำดับของ Form1.LoadSentHistory
    ''' </summary>
    Private Sub LoadSentHistoryReadOnly(connStr As String, cacheFile As String, sentDict As Dictionary(Of String, Tuple(Of String, String, String, String, String)))
        sentDict.Clear()

        ' 1. โหลดจาก local cache TSV
        If File.Exists(cacheFile) Then
            Dim tsvCount As Integer = 0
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
                            Dim rDate = If(parts.Length >= 6, parts(5).Trim(), "")
                            If Not String.IsNullOrEmpty(sSn) Then
                                sentDict(sSn) = Tuple.Create(cSn, rTime, wDate, sDate, rDate)
                                tsvCount += 1
                            End If
                        End If
                    End If
                    line = sr.ReadLine()
                End While
            End Using
            Log("โหลดจากไฟล์ cache TSV สำเร็จ: " & tsvCount.ToString("N0") & " รายการ")
        Else
            Log("ไม่พบไฟล์ cache TSV: " & cacheFile)
        End If

        ' 2. โหลดจาก PostgreSQL ตาราง public.socs_sent_history (Read-only)
        Using con As New Npgsql.NpgsqlConnection(connStr)
            con.Open()
            Dim dtHistory As New DataTable()
            Dim hasReadyCol As Boolean = True

            Try
                Dim daHistory As New Npgsql.NpgsqlDataAdapter("SELECT soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts FROM public.socs_sent_history", con)
                daHistory.Fill(dtHistory)
            Catch exCol As Exception
                ' กรณีตารางเดิมยังไม่มีคอลัมน์ soc_ready_to_ship_ts หรือยังไม่มีตาราง
                hasReadyCol = False
                Try
                    Dim daHistoryOld As New Npgsql.NpgsqlDataAdapter("SELECT soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date FROM public.socs_sent_history", con)
                    daHistoryOld.Fill(dtHistory)
                    Log("ตาราง public.socs_sent_history ยังไม่มีคอลัมน์ soc_ready_to_ship_ts (จะถูกเพิ่มให้อัตโนมัติตอนกดอัพเดท)")
                Catch exTbl As Exception
                    Log("ไม่พบตาราง public.socs_sent_history ใน DB (จะถูกสร้างให้อัตโนมัติตอนกดอัพเดท)")
                End Try
            End Try

            For Each r As DataRow In dtHistory.Rows
                Dim sSn As String = If(IsDBNull(r("soc_sn")), "", r("soc_sn").ToString().Trim())
                If Not String.IsNullOrEmpty(sSn) Then
                    Dim cSn As String = If(IsDBNull(r("card_sn")), "", r("card_sn").ToString().Trim())
                    Dim rTime As String = If(IsDBNull(r("soc_receipt_time")), "", r("soc_receipt_time").ToString().Trim())
                    Dim wDate As String = If(IsDBNull(r("soc_wip_date")), "", r("soc_wip_date").ToString().Trim())
                    Dim sDate As String = If(IsDBNull(r("soc_ship_date")), "", r("soc_ship_date").ToString().Trim())
                    Dim rDate As String = If(hasReadyCol AndAlso Not IsDBNull(r("soc_ready_to_ship_ts")), r("soc_ready_to_ship_ts").ToString().Trim(), "")
                    sentDict(sSn) = Tuple.Create(cSn, rTime, wDate, sDate, rDate)
                End If
            Next
            Log("โหลดจาก DB public.socs_sent_history สำเร็จ: " & dtHistory.Rows.Count.ToString("N0") & " รายการ")
        End Using

        ' 3. ถ้ายังว่างอยู่ ให้ bootstrap จากไฟล์ socs*.json ในโฟลเดอร์เดียวกับ cacheFile
        Dim jsonDir As String = Path.GetDirectoryName(cacheFile)
        If sentDict.Count = 0 AndAlso Not String.IsNullOrEmpty(jsonDir) AndAlso Directory.Exists(jsonDir) Then
            Dim jsonFiles = Directory.GetFiles(jsonDir, "socs*.json").OrderBy(Function(f) New FileInfo(f).LastWriteTime).ToList()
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
                    Log("ข้ามไฟล์ JSON ที่อ่านไม่ได้: " & Path.GetFileName(jf) & " (" & exFile.Message & ")")
                End Try
            Next
            Log("Bootstrap ประวัติจากไฟล์ socs*.json สำเร็จ: " & sentDict.Count.ToString("N0") & " รายการ")
        End If
    End Sub

    Private Function LoadObaDates(connStr As String) As Dictionary(Of String, String)
        Dim obaMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Using con As New Npgsql.NpgsqlConnection(connStr)
            con.Open()
            Dim da As New Npgsql.NpgsqlDataAdapter("SELECT socs, date_oba FROM public.socshistory WHERE date_r IS NOT NULL AND date_oba IS NOT NULL", con)
            Dim dt As New DataTable()
            da.Fill(dt)

            For Each r As DataRow In dt.Rows
                Dim socSn As String = If(IsDBNull(r("socs")), "", r("socs").ToString().Trim())
                Dim dateOba As String = If(IsDBNull(r("date_oba")), "", r("date_oba").ToString().Trim())
                If Not String.IsNullOrEmpty(socSn) AndAlso Not String.IsNullOrWhiteSpace(dateOba) Then
                    obaMap(socSn) = dateOba
                End If
            Next
        End Using
        Log("โหลดค่า date_oba จาก public.socshistory สำเร็จ: " & obaMap.Count.ToString("N0") & " รายการ")
        Return obaMap
    End Function

    Private Sub btnPreview_Click(sender As Object, e As EventArgs) Handles btnPreview.Click
        Try
            btnPreview.Enabled = False
            btnUpdate.Enabled = False
            dgvPreview.Rows.Clear()
            _pendingUpdates.Clear()
            txtLog.Clear()

            Dim connStr As String = txtConnStr.Text.Trim()
            Dim cacheFile As String = txtCacheFile.Text.Trim()

            Log("เริ่มตรวจสอบข้อมูล (โหมด Preview - ยังไม่มีการแก้ไขข้อมูลหรือสร้างไฟล์ JSON)...")
            LoadSentHistoryReadOnly(connStr, cacheFile, _sentDict)
            Dim obaMap = LoadObaDates(connStr)

            Dim shippedCount As Integer = 0
            Dim alreadyUpToDateCount As Integer = 0
            Dim noObaCount As Integer = 0

            For Each kvp In _sentDict
                Dim socSn As String = kvp.Key
                Dim item = kvp.Value
                Dim cardSn As String = item.Item1
                Dim receiptTime As String = item.Item2
                Dim wipDate As String = item.Item3
                Dim shipDate As String = item.Item4
                Dim oldReady As String = item.Item5

                ' เฉพาะรายการที่มี soc_ship_date แล้วเท่านั้น
                If String.IsNullOrWhiteSpace(shipDate) Then Continue For
                shippedCount += 1

                If Not obaMap.ContainsKey(socSn) Then
                    noObaCount += 1
                    Continue For
                End If

                Dim newReady As String = obaMap(socSn)
                If String.IsNullOrWhiteSpace(oldReady) OrElse Not IsSameDate(oldReady, newReady) Then
                    _pendingUpdates(socSn) = Tuple.Create(socSn, cardSn, receiptTime, wipDate, shipDate, newReady)
                    dgvPreview.Rows.Add(socSn, cardSn, shipDate, oldReady, newReady)
                Else
                    alreadyUpToDateCount += 1
                End If
            Next

            lblSummary.Text = String.Format(
                "ประวัติทั้งหมด: {0:N0} | มี soc_ship_date แล้ว: {1:N0} | จะอัพเดท soc_ready_to_ship_ts: {2:N0} | อัพเดทแล้ว: {3:N0} | ไม่มี date_oba: {4:N0}",
                _sentDict.Count, shippedCount, _pendingUpdates.Count, alreadyUpToDateCount, noObaCount)

            Log("ตรวจสอบเสร็จสิ้น -> พบรายการที่จะอัพเดททั้งหมด " & _pendingUpdates.Count.ToString("N0") & " รายการ")
            btnUpdate.Enabled = (_pendingUpdates.Count > 0)
        Catch ex As Exception
            Log("เกิดข้อผิดพลาดตอนตรวจสอบ: " & ex.Message)
            MessageBox.Show("เกิดข้อผิดพลาด: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            btnPreview.Enabled = True
        End Try
    End Sub

    Private Sub btnUpdate_Click(sender As Object, e As EventArgs) Handles btnUpdate.Click
        If _pendingUpdates.Count = 0 Then
            MessageBox.Show("ไม่มีรายการที่ต้องอัพเดท", "แจ้งเตือน", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim confirm = MessageBox.Show(
            "ยืนยันการอัพเดท soc_ready_to_ship_ts สำหรับรายการที่มี soc_ship_date แล้วจำนวน " & _pendingUpdates.Count.ToString("N0") & " รายการ?" & Environment.NewLine &
            "(ระบบจะอัพเดทเฉพาะตาราง public.socs_sent_history และไฟล์ cache TSV โดยไม่สร้างไฟล์ JSON)",
            "ยืนยันการอัพเดท",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question)

        If confirm <> DialogResult.Yes Then Return

        Try
            btnPreview.Enabled = False
            btnUpdate.Enabled = False

            Dim connStr As String = txtConnStr.Text.Trim()
            Dim cacheFile As String = txtCacheFile.Text.Trim()

            ' 1. อัพเดทข้อมูลใน PostgreSQL public.socs_sent_history
            Using con As New Npgsql.NpgsqlConnection(connStr)
                con.Open()

                Dim cmdCreate As New Npgsql.NpgsqlCommand(
                    "CREATE TABLE IF NOT EXISTS public.socs_sent_history (" &
                    "soc_sn VARCHAR(100) PRIMARY KEY, " &
                    "card_sn VARCHAR(100), " &
                    "soc_receipt_time VARCHAR(100), " &
                    "soc_wip_date VARCHAR(100), " &
                    "soc_ship_date VARCHAR(100), " &
                    "soc_ready_to_ship_ts VARCHAR(100), " &
                    "last_sent_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP);", con)
                cmdCreate.ExecuteNonQuery()

                Dim cmdAlter As New Npgsql.NpgsqlCommand(
                    "ALTER TABLE public.socs_sent_history ADD COLUMN IF NOT EXISTS soc_ready_to_ship_ts VARCHAR(100);", con)
                cmdAlter.ExecuteNonQuery()

                Try
                    Using cmdTemp As New Npgsql.NpgsqlCommand(
                        "DROP TABLE IF EXISTS temp_ready_backfill; " &
                        "CREATE TEMP TABLE temp_ready_backfill (" &
                        "soc_sn VARCHAR(100), card_sn VARCHAR(100), soc_receipt_time VARCHAR(100), " &
                        "soc_wip_date VARCHAR(100), soc_ship_date VARCHAR(100), soc_ready_to_ship_ts VARCHAR(100));", con)
                        cmdTemp.ExecuteNonQuery()
                    End Using

                    Using importer = con.BeginBinaryImport("COPY temp_ready_backfill (soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts) FROM STDIN (FORMAT BINARY)")
                        For Each kvp In _pendingUpdates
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

                    Dim upsertSql As String =
                        "INSERT INTO public.socs_sent_history (soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts, last_sent_at) " &
                        "SELECT soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts, CURRENT_TIMESTAMP FROM temp_ready_backfill " &
                        "ON CONFLICT (soc_sn) DO UPDATE SET " &
                        "soc_ready_to_ship_ts = EXCLUDED.soc_ready_to_ship_ts, " &
                        "last_sent_at = CURRENT_TIMESTAMP; " &
                        "DROP TABLE IF EXISTS temp_ready_backfill;"
                    Using cmdMerge As New Npgsql.NpgsqlCommand(upsertSql, con)
                        cmdMerge.ExecuteNonQuery()
                    End Using
                    Log("อัพเดท DB public.socs_sent_history สำเร็จ (Binary COPY): " & _pendingUpdates.Count.ToString("N0") & " รายการ")
                Catch exCopy As Exception
                    Log("Binary COPY ไม่สำเร็จ (" & exCopy.Message & ") -> เปลี่ยนมาใช้ Transaction Upsert...")
                    Using trans = con.BeginTransaction()
                        Using cmdUpsert = con.CreateCommand()
                            cmdUpsert.Transaction = trans
                            cmdUpsert.CommandText =
                                "INSERT INTO public.socs_sent_history (soc_sn, card_sn, soc_receipt_time, soc_wip_date, soc_ship_date, soc_ready_to_ship_ts, last_sent_at) " &
                                "VALUES (@soc_sn, @card_sn, @receipt_time, @wip_date, @ship_date, @ready_ts, CURRENT_TIMESTAMP) " &
                                "ON CONFLICT (soc_sn) DO UPDATE SET " &
                                "soc_ready_to_ship_ts = EXCLUDED.soc_ready_to_ship_ts, " &
                                "last_sent_at = CURRENT_TIMESTAMP;"

                            Dim pSoc = cmdUpsert.Parameters.Add("@soc_sn", NpgsqlTypes.NpgsqlDbType.Varchar)
                            Dim pCard = cmdUpsert.Parameters.Add("@card_sn", NpgsqlTypes.NpgsqlDbType.Varchar)
                            Dim pRec = cmdUpsert.Parameters.Add("@receipt_time", NpgsqlTypes.NpgsqlDbType.Varchar)
                            Dim pWip = cmdUpsert.Parameters.Add("@wip_date", NpgsqlTypes.NpgsqlDbType.Varchar)
                            Dim pShip = cmdUpsert.Parameters.Add("@ship_date", NpgsqlTypes.NpgsqlDbType.Varchar)
                            Dim pReady = cmdUpsert.Parameters.Add("@ready_ts", NpgsqlTypes.NpgsqlDbType.Varchar)

                            For Each kvp In _pendingUpdates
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
                    Log("อัพเดท DB public.socs_sent_history สำเร็จ (Transaction): " & _pendingUpdates.Count.ToString("N0") & " รายการ")
                End Try
            End Using

            ' 2. อัพเดท _sentDict ในหน่วยความจำ
            For Each kvp In _pendingUpdates
                Dim item = kvp.Value
                _sentDict(item.Item1) = Tuple.Create(item.Item2, item.Item3, item.Item4, item.Item5, item.Item6)
            Next

            ' 3. สำรองไฟล์ cache เดิมแล้วเขียนไฟล์ cache TSV ใหม่ (ไม่สร้างไฟล์ JSON)
            Dim cacheDir As String = Path.GetDirectoryName(cacheFile)
            If Not String.IsNullOrEmpty(cacheDir) AndAlso Not Directory.Exists(cacheDir) Then
                Directory.CreateDirectory(cacheDir)
            End If

            If File.Exists(cacheFile) Then
                Dim backupPath As String = Path.Combine(
                    cacheDir,
                    Path.GetFileNameWithoutExtension(cacheFile) & "_backup_" & DateTime.Now.ToString("yyyyMMddHHmmss") & Path.GetExtension(cacheFile))
                File.Copy(cacheFile, backupPath, True)
                Log("สำรองไฟล์ cache เดิมไว้ที่: " & backupPath)
            End If

            Using sw As New StreamWriter(cacheFile, False)
                For Each kvp In _sentDict
                    sw.WriteLine(String.Join(ControlChars.Tab, kvp.Key, kvp.Value.Item1, kvp.Value.Item2, kvp.Value.Item3, kvp.Value.Item4, kvp.Value.Item5))
                Next
            End Using
            Log("อัพเดทไฟล์ cache TSV สำเร็จ: " & cacheFile & " (ทั้งหมด " & _sentDict.Count.ToString("N0") & " รายการ)")
            Log("เสร็จสมบูรณ์ (ไม่มีการสร้างไฟล์ JSON)")

            Dim updatedCount As Integer = _pendingUpdates.Count
            _pendingUpdates.Clear()
            lblSummary.Text = "อัพเดทเสร็จสมบูรณ์แล้วจำนวน " & updatedCount.ToString("N0") & " รายการ (ไม่สร้างไฟล์ JSON)"

            MessageBox.Show(
                "อัพเดท soc_ready_to_ship_ts สำเร็จจำนวน " & updatedCount.ToString("N0") & " รายการ" & Environment.NewLine &
                "(ไม่มีการสร้างไฟล์ JSON)",
                "สำเร็จ",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
        Catch ex As Exception
            Log("เกิดข้อผิดพลาดตอนอัพเดท: " & ex.Message)
            MessageBox.Show("เกิดข้อผิดพลาดตอนอัพเดท: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            btnPreview.Enabled = True
        End Try
    End Sub
End Class
