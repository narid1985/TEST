<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class FormUpdateReady
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.lblConn = New System.Windows.Forms.Label()
        Me.txtConnStr = New System.Windows.Forms.TextBox()
        Me.lblCache = New System.Windows.Forms.Label()
        Me.txtCacheFile = New System.Windows.Forms.TextBox()
        Me.btnPreview = New System.Windows.Forms.Button()
        Me.btnUpdate = New System.Windows.Forms.Button()
        Me.lblSummary = New System.Windows.Forms.Label()
        Me.dgvPreview = New System.Windows.Forms.DataGridView()
        Me.colSocSn = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.colCardSn = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.colShipDate = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.colOldReady = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.colNewReady = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.txtLog = New System.Windows.Forms.TextBox()
        CType(Me.dgvPreview, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'lblConn
        '
        Me.lblConn.AutoSize = True
        Me.lblConn.Location = New System.Drawing.Point(12, 15)
        Me.lblConn.Name = "lblConn"
        Me.lblConn.Size = New System.Drawing.Size(112, 13)
        Me.lblConn.TabIndex = 0
        Me.lblConn.Text = "PostgreSQL ConnStr:"
        '
        'txtConnStr
        '
        Me.txtConnStr.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtConnStr.Location = New System.Drawing.Point(130, 12)
        Me.txtConnStr.Name = "txtConnStr"
        Me.txtConnStr.Size = New System.Drawing.Size(742, 20)
        Me.txtConnStr.TabIndex = 1
        '
        'lblCache
        '
        Me.lblCache.AutoSize = True
        Me.lblCache.Location = New System.Drawing.Point(12, 41)
        Me.lblCache.Name = "lblCache"
        Me.lblCache.Size = New System.Drawing.Size(102, 13)
        Me.lblCache.TabIndex = 2
        Me.lblCache.Text = "Cache TSV File:"
        '
        'txtCacheFile
        '
        Me.txtCacheFile.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtCacheFile.Location = New System.Drawing.Point(130, 38)
        Me.txtCacheFile.Name = "txtCacheFile"
        Me.txtCacheFile.Size = New System.Drawing.Size(742, 20)
        Me.txtCacheFile.TabIndex = 3
        '
        'btnPreview
        '
        Me.btnPreview.Location = New System.Drawing.Point(12, 68)
        Me.btnPreview.Name = "btnPreview"
        Me.btnPreview.Size = New System.Drawing.Size(180, 32)
        Me.btnPreview.TabIndex = 4
        Me.btnPreview.Text = "1. ตรวจสอบข้อมูล (Preview)"
        Me.btnPreview.UseVisualStyleBackColor = True
        '
        'btnUpdate
        '
        Me.btnUpdate.Enabled = False
        Me.btnUpdate.Location = New System.Drawing.Point(202, 68)
        Me.btnUpdate.Name = "btnUpdate"
        Me.btnUpdate.Size = New System.Drawing.Size(260, 32)
        Me.btnUpdate.TabIndex = 5
        Me.btnUpdate.Text = "2. อัพเดท soc_ready_to_ship_ts (ไม่สร้าง JSON)"
        Me.btnUpdate.UseVisualStyleBackColor = True
        '
        'lblSummary
        '
        Me.lblSummary.AutoSize = True
        Me.lblSummary.Font = New System.Drawing.Font("Microsoft Sans Serif", 9.0!, System.Drawing.FontStyle.Bold)
        Me.lblSummary.Location = New System.Drawing.Point(12, 110)
        Me.lblSummary.Name = "lblSummary"
        Me.lblSummary.Size = New System.Drawing.Size(280, 15)
        Me.lblSummary.TabIndex = 6
        Me.lblSummary.Text = "กดปุ่ม '1. ตรวจสอบข้อมูล (Preview)' เพื่อดูรายการที่จะอัพเดท"
        '
        'dgvPreview
        '
        Me.dgvPreview.AllowUserToAddRows = False
        Me.dgvPreview.AllowUserToDeleteRows = False
        Me.dgvPreview.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.dgvPreview.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill
        Me.dgvPreview.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvPreview.Columns.AddRange(New System.Windows.Forms.DataGridViewColumn() {Me.colSocSn, Me.colCardSn, Me.colShipDate, Me.colOldReady, Me.colNewReady})
        Me.dgvPreview.Location = New System.Drawing.Point(12, 132)
        Me.dgvPreview.Name = "dgvPreview"
        Me.dgvPreview.ReadOnly = True
        Me.dgvPreview.Size = New System.Drawing.Size(860, 300)
        Me.dgvPreview.TabIndex = 7
        '
        'colSocSn
        '
        Me.colSocSn.HeaderText = "soc_sn"
        Me.colSocSn.Name = "colSocSn"
        Me.colSocSn.ReadOnly = True
        '
        'colCardSn
        '
        Me.colCardSn.HeaderText = "card_sn"
        Me.colCardSn.Name = "colCardSn"
        Me.colCardSn.ReadOnly = True
        '
        'colShipDate
        '
        Me.colShipDate.HeaderText = "soc_ship_date"
        Me.colShipDate.Name = "colShipDate"
        Me.colShipDate.ReadOnly = True
        '
        'colOldReady
        '
        Me.colOldReady.HeaderText = "soc_ready_to_ship_ts (เดิม)"
        Me.colOldReady.Name = "colOldReady"
        Me.colOldReady.ReadOnly = True
        '
        'colNewReady
        '
        Me.colNewReady.HeaderText = "soc_ready_to_ship_ts (ใหม่จาก date_oba)"
        Me.colNewReady.Name = "colNewReady"
        Me.colNewReady.ReadOnly = True
        '
        'txtLog
        '
        Me.txtLog.Anchor = CType(((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtLog.Location = New System.Drawing.Point(12, 440)
        Me.txtLog.Multiline = True
        Me.txtLog.Name = "txtLog"
        Me.txtLog.ReadOnly = True
        Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
        Me.txtLog.Size = New System.Drawing.Size(860, 120)
        Me.txtLog.TabIndex = 8
        '
        'FormUpdateReady
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(884, 572)
        Me.Controls.Add(Me.txtLog)
        Me.Controls.Add(Me.dgvPreview)
        Me.Controls.Add(Me.lblSummary)
        Me.Controls.Add(Me.btnUpdate)
        Me.Controls.Add(Me.btnPreview)
        Me.Controls.Add(Me.txtCacheFile)
        Me.Controls.Add(Me.lblCache)
        Me.Controls.Add(Me.txtConnStr)
        Me.Controls.Add(Me.lblConn)
        Me.Name = "FormUpdateReady"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Update soc_ready_to_ship_ts (Shipped Only - No JSON)"
        CType(Me.dgvPreview, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()
    End Sub

    Friend WithEvents lblConn As Label
    Friend WithEvents txtConnStr As TextBox
    Friend WithEvents lblCache As Label
    Friend WithEvents txtCacheFile As TextBox
    Friend WithEvents btnPreview As Button
    Friend WithEvents btnUpdate As Button
    Friend WithEvents lblSummary As Label
    Friend WithEvents dgvPreview As DataGridView
    Friend WithEvents colSocSn As DataGridViewTextBoxColumn
    Friend WithEvents colCardSn As DataGridViewTextBoxColumn
    Friend WithEvents colShipDate As DataGridViewTextBoxColumn
    Friend WithEvents colOldReady As DataGridViewTextBoxColumn
    Friend WithEvents colNewReady As DataGridViewTextBoxColumn
    Friend WithEvents txtLog As TextBox
End Class
