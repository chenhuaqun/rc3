Imports System.io
Imports System.Data
Imports System.Data.OleDb
Imports Microsoft.Win32
Imports System.Management
Imports System.Security.Cryptography
Imports System.Threading.Tasks
Imports System.Text
Imports System.Linq

Module MdlMain
    Declare Function DogRead_Str Lib "Win32dll" Alias "DogRead" (ByVal DogBytes As Integer, ByVal DogAddr As Integer, ByVal DogData As String) As Integer

    '全局常量声明
    Public Const g_WebSite As String = "https://richen.dpdns.org/"

    '全局变量声明
    Public g_Module As String = ""
    Public g_Kjrq As Date = Now()
    Public g_Dwrq As Date = Now() '起用日期
    Public g_Kjqj As String = g_Kjrq.Year.ToString("0000") & g_Kjrq.Month.ToString("00") '会计期间
    Public g_User_Account As String = "ADMIN"
    Public g_User_DspName As String = "系统管理员"
    Public g_Dwdm As String = "0000"
    Public g_Dwmc As String = "杭州锐创软件有限公司"
    Public g_PrnDwmc As String = "杭州锐创软件有限公司"
    Public g_PrnDwmc_EN As String = "HANGZHOU RICHEN SOFTWARE CO,.LTD"
    Public g_Demo As Integer = 0 '试用版
    Public g_Wbdm As String = ""

    Public g_CpdmText As String = "物料编码"
    Public g_CpmcText As String = "物料描述"

    Public g_FormatSl As String = "N4" '数量小数位格式
    Public g_FormatSl0 As String = "0.0000;;#.#"
    Public g_FormatInt As String = "N0" '数量小数位格式
    Public g_FormatInt0 As String = "0;;#.#"
    Public g_FormatJe As String = "N2" '金额小数位格式
    Public g_FormatJe0 As String = "0.00;;#.#"
    Public g_FormatJe1 As String = "0.00;0.00;#.#"
    Public g_FormatDj As String = "N4" '单价小数位格式
    Public g_FormatDj0 As String = "0.0000;;#.#"
    Public g_FormatPer As String = "0.00%;;#.#%"

    '数据源信息
    Public PubStrDatabaseServer As String = "."
    Public PubStrDatabaseName As String = "RCSYSTEM"
    Public PubStrUserName As String = "SA"
    Public PubStrPassword As String = ""
    'MS_SQL
    Public sysOleDbConn As New OleDbConnection
    Public rcOleDbConn As New OleDbConnection
    Public sysConnectionString As String
    Public rcConnectionString As String

    <STAThread()>
    Sub Main()
        '检查新版本
        Dim sourceFileName As String = Path.Combine(Application.StartupPath, "update\rcerm.exe")
        Dim destFileName As String = Path.Combine(Application.StartupPath, "rcerm.exe")
        If File.Exists(destFileName) Then
            File.Delete(destFileName)
        End If
        If File.Exists(sourceFileName) Then
            File.Move(sourceFileName, destFileName)
            System.Diagnostics.Process.Start(destFileName)
            Application.Exit()
        End If

        'HTTP 更新检查（每周一次，后台静默执行）
        MdlUpdate.StartupCheck()

        '读取数据源配置文件并解密
        Dim c As New models.rcCryptography
        Dim rcFileName As String = Path.Combine(Application.StartupPath, "richen.config")
        If Not File.Exists(rcFileName) Then
            Dim rcFrmDataSource As New models.FrmDataSource
            If Not rcFrmDataSource.ShowDialog() = DialogResult.OK Then
                Application.Exit()
            End If
        End If
        If Not File.Exists(rcFileName) Then
            MsgBox("运行系统，必须配置系统数据库信息！")
            Exit Sub
        End If
        Using rcStreamReader As StreamReader = File.OpenText(rcFileName)
            PubStrDatabaseServer = Trim(rcStreamReader.ReadLine)
            If PubStrDatabaseServer.Length <> 0 Then
                PubStrDatabaseServer = Trim(c.DeCryptography(PubStrDatabaseServer))
            Else
                PubStrDatabaseServer = ""
            End If
            PubStrDatabaseName = Trim(rcStreamReader.ReadLine)
            If PubStrDatabaseName.Length <> 0 Then
                PubStrDatabaseName = Trim(c.DeCryptography(PubStrDatabaseName))
            Else
                PubStrDatabaseName = ""
            End If
            PubStrUserName = Trim(rcStreamReader.ReadLine)
            If PubStrUserName.Length <> 0 Then
                PubStrUserName = Trim(c.DeCryptography(PubStrUserName))
            Else
                PubStrUserName = ""
            End If
            PubStrPassword = Trim(rcStreamReader.ReadLine)
            If PubStrPassword.Length <> 0 Then
                PubStrPassword = Trim(c.DeCryptography(PubStrPassword))
            Else
                PubStrPassword = ""
            End If
        End Using
        'SQL Server
        'sysConnectionString = "Provider=SQLOLEDB.1;OLE DB Services=-1;Data Source=" & PubStrDatabaseServer & ";Initial Catalog=" & PubStrDatabaseName & ";User ID=" & PubStrUserName & ";PWD=" & PubStrPassword 'Integrated Security=SSPI;
        'Orcal 9.i
        sysConnectionString = "Provider=OraOLEDB.Oracle.1;Persist Security Info=False;Data Source = (DESCRIPTION = (ADDRESS_LIST = (ADDRESS = (PROTOCOL = TCP)(HOST = " & PubStrDatabaseServer & ")(PORT = 1521)))(CONNECT_DATA = (SERVICE_NAME = " & PubStrDatabaseName & ")));User ID=" & PubStrUserName & ";Password=" & PubStrPassword ' &";Pooling = false" 'Integrated Security=SSPI;
        sysOleDbConn.ConnectionString = sysConnectionString
        '检查能否建立连接
        Try
            sysOleDbConn.Open()
        Catch ex As Exception
            MsgBox("对不起，数据库服务器连接不上。" & Chr(13) & "请稍后再试或与系统管理员联系。" & Chr(13) & Chr(13) & ex.Message, MsgBoxStyle.Information + MsgBoxStyle.OkOnly, "提示信息")
            Application.Exit()
        Finally
            sysOleDbConn.Close()
        End Try
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        '所有「帮助」按钮与「帮助(&H)」菜单的挂接统一在此启动，
        '须早于登录窗体创建，登录窗口上的帮助按钮才会生效
        MdlHelp.StartAutoAttach()
        '操作员登陆
        Try
            '等待一秒
            System.Threading.Thread.Sleep(2000) ' 等待1秒(New TimeSpan(0, 0, 1)))
            'MsgBox("准备显示登录窗口")
            Dim rcFrmUserLogin As New FrmUserLogin
            If rcFrmUserLogin.ShowDialog() = DialogResult.OK Then
                Dim currentDeviceCode = Task.Run(Function() GetDeviceCode()).Result
                Dim activationFile = Path.Combine(Application.StartupPath, "license", "license.dat")

                If Not File.Exists(activationFile) Then
                    Dim result = MsgBox("未检测到许可证文件，请先注册和激活。", MsgBoxStyle.OkCancel + MsgBoxStyle.Information, "提示信息")
                    If result = MsgBoxResult.Ok Then
                        Dim frmReg As New FrmRegister
                        frmReg.ShowDialog()
                    End If
                    If Not File.Exists(activationFile) Then
                        MsgBox("未激活程序，将退出系统。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
                        Application.Exit()
                        Return
                    End If
                Else
                    Try
                        Dim content = File.ReadAllText(activationFile)
                        Dim parts = content.Split("|"c)
                        Dim blnDeviceMatched As Boolean = (parts.Length >= 1) AndAlso
                            (String.Equals(parts(0), currentDeviceCode, StringComparison.OrdinalIgnoreCase) OrElse
                             String.Equals(parts(0), Task.Run(Function() GetDeviceCodeLegacy()).Result, StringComparison.OrdinalIgnoreCase))
                        If Not blnDeviceMatched Then
                            Dim result = MsgBox("检测到硬件变更，设备ID不匹配，请重新激活。", MsgBoxStyle.OkCancel + MsgBoxStyle.Information, "提示信息")
                            If result = MsgBoxResult.Ok Then
                                Dim frmReg As New FrmRegister
                                frmReg.ShowDialog()
                            End If
                            If Not File.Exists(activationFile) Then
                                MsgBox("未激活程序，将退出系统。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
                                Application.Exit()
                                Return
                            End If
                        End If
                    Catch ex As Exception
                        MsgBox("读取许可证文件失败，请重新激活。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
                        Dim frmReg As New FrmRegister
                        frmReg.ShowDialog()
                        If Not File.Exists(activationFile) Then
                            Application.Exit()
                            Return
                        End If
                    End Try
                End If

                Application.Run(New FrmMain)
            Else
                Application.Exit()
            End If
        Catch ex As Exception
            MsgBox("主程序异常：" & ex.Message)
            Application.Exit()
        End Try
    End Sub

    'Function getOeBegin(ByVal intYear As Integer, ByVal intMonth As Integer) As Date
    '    '取会计期间开始日期
    '    ReadOnly rcOleDbDataAdpt As New OleDbDataAdapter
    '    Dim rcDataset As New DataSet
    '    '建立命令
    '    Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
    '    Try
    '        rcOleDbConn.Open()
    '        rcOleDbCommand.Connection = rcOleDbConn
    '        rcOleDbCommand.CommandTimeout = 300
    '        rcOleDbCommand.CommandType = CommandType.Text
    '        rcOleDbCommand.CommandText = "SELECT OeBegin FROM rc_yj WHERE ny = ? "
    '        rcOleDbCommand.Parameters.Clear()
    '        rcOleDbCommand.Parameters.Add("@ny", OleDbType.VarChar, 6).Value = Replace(RSet(intYear, 4) & RSet(intMonth, 2), " ", "0")
    '        rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
    '        If Not rcDataset.Tables("rc_yj") Is Nothing Then
    '            rcDataset.Tables("rc_yj").Clear()
    '        End If
    '        rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
    '    Catch ex As Exception
    '        MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
    '        Return Today
    '    Finally
    '        rcOleDbConn.Close()
    '    End Try
    '    If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
    '        MsgBox("没有符合条件的数据。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
    '        Return Today
    '    Else
    '        Return rcDataset.Tables("rc_yj").Rows(0).Item("OeBegin")
    '    End If
    'End Function

    'Function getOeEnd(ByVal intYear As Integer, ByVal intMonth As Integer) As Date
    '    '取会计期间终止日期
    '    ReadOnly rcOleDbDataAdpt As New OleDbDataAdapter
    '    Dim rcDataset As New DataSet
    '    '建立命令
    '    Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
    '    Try
    '        rcOleDbConn.Open()
    '        rcOleDbCommand.Connection = rcOleDbConn
    '        rcOleDbCommand.CommandTimeout = 300
    '        rcOleDbCommand.CommandType = CommandType.Text
    '        rcOleDbCommand.CommandText = "SELECT OeEnd FROM rc_yj WHERE ny = ? "
    '        rcOleDbCommand.Parameters.Clear()
    '        rcOleDbCommand.Parameters.Add("@ny", OleDbType.VarChar, 6).Value = Replace(RSet(intYear, 4) & RSet(intMonth, 2), " ", "0")
    '        rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
    '        If Not rcDataset.Tables("rc_yj") Is Nothing Then
    '            rcDataset.Tables("rc_yj").Clear()
    '        End If
    '        rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
    '    Catch ex As Exception
    '        MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
    '        Return Today
    '    Finally
    '        rcOleDbConn.Close()
    '    End Try
    '    If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
    '        MsgBox("没有符合条件的数据。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
    '        Return Today
    '    Else
    '        Return rcDataset.Tables("rc_yj").Rows(0).Item("OeEnd")
    '    End If
    'End Function

    'Function getOeKjqj(ByVal dateRq As Date) As String
    '    '取会计期间
    '    ReadOnly rcOleDbDataAdpt As New OleDbDataAdapter
    '    Dim rcDataset As New DataSet
    '    '建立命令
    '    Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
    '    Try
    '        rcOleDbConn.Open()
    '        rcOleDbCommand.Connection = rcOleDbConn
    '        rcOleDbCommand.CommandTimeout = 300
    '        rcOleDbCommand.CommandType = CommandType.Text
    '        rcOleDbCommand.CommandText = "SELECT ny FROM rc_yj WHERE OeBegin <= ? and OeEnd >= ?"
    '        rcOleDbCommand.Parameters.Clear()
    '        rcOleDbCommand.Parameters.Add("@OeBegin", OleDbType.Date, 8).Value = dateRq
    '        rcOleDbCommand.Parameters.Add("@OeEnd", OleDbType.Date, 8).Value = dateRq
    '        rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
    '        If Not rcDataset.Tables("rc_yj") Is Nothing Then
    '            rcDataset.Tables("rc_yj").Clear()
    '        End If
    '        rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
    '    Catch ex As Exception
    '        MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
    '        Return "200801"
    '    Finally
    '        rcOleDbConn.Close()
    '    End Try
    '    If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
    '        MsgBox("没有符合条件的数据。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
    '        Return "200801"
    '    Else
    '        Return rcDataset.Tables("rc_yj").Rows(0).Item("ny")
    '    End If
    'End Function

    Function GetInvBegin(ByVal intYear As Integer, ByVal intMonth As Integer) As Date
        '取会计期间开始日期
        Dim rcOleDbDataAdpt As New OleDbDataAdapter
        Dim rcDataset As New DataSet
        '建立命令
        Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
        Try
            rcOleDbConn.Open()
            rcOleDbCommand.Connection = rcOleDbConn
            rcOleDbCommand.CommandTimeout = 300
            rcOleDbCommand.CommandType = CommandType.Text
            rcOleDbCommand.CommandText = "SELECT InvBegin FROM rc_yj WHERE ny = ? "
            rcOleDbCommand.Parameters.Clear()
            rcOleDbCommand.Parameters.Add("@ny", OleDbType.VarChar, 6).Value = Replace(RSet(intYear, 4) & RSet(intMonth, 2), " ", "0")
            rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
            If rcDataset.Tables("rc_yj") IsNot Nothing Then
                rcDataset.Tables("rc_yj").Clear()
            End If
            rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
        Catch ex As Exception
            MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
            Return Today
        Finally
            rcOleDbConn.Close()
        End Try
        If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
            MsgBox("没有符合条件的会计期间。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
            Return Today
        Else
            Return rcDataset.Tables("rc_yj").Rows(0).Item("InvBegin")
        End If
    End Function

    Function GetInvEnd(ByVal intYear As Integer, ByVal intMonth As Integer) As Date
        '取会计期间终止日期
        Dim rcOleDbDataAdpt As New OleDbDataAdapter
        Dim rcDataset As New DataSet
        '建立命令
        Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
        rcOleDbConn.Open()
        rcOleDbCommand.Connection = rcOleDbConn
        rcOleDbCommand.CommandTimeout = 300
        rcOleDbCommand.CommandType = CommandType.Text
        Try
            rcOleDbCommand.CommandText = "SELECT InvEnd FROM rc_yj WHERE ny = ? "
            rcOleDbCommand.Parameters.Clear()
            rcOleDbCommand.Parameters.Add("@ny", OleDbType.VarChar, 6).Value = Replace(RSet(intYear, 4) & RSet(intMonth, 2), " ", "0")
            rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
            If rcDataset.Tables("rc_yj") IsNot Nothing Then
                rcDataset.Tables("rc_yj").Clear()
            End If
            rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
        Catch ex As Exception
            MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
            Return Today
        Finally
            rcOleDbConn.Close()
        End Try
        If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
            MsgBox("没有符合条件的会计期间。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
            Return Today
        Else
            Return rcDataset.Tables("rc_yj").Rows(0).Item("InvEnd")
        End If
    End Function

    Function GetInvKjqj(ByVal dateRq As Date) As String
        '取会计期间
        Dim rcOleDbDataAdpt As New OleDbDataAdapter
        Dim rcDataset As New DataSet
        '建立命令
        Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
        Try
            rcOleDbConn.Open()
            rcOleDbCommand.Connection = rcOleDbConn
            rcOleDbCommand.CommandTimeout = 300
            rcOleDbCommand.CommandType = CommandType.Text
            rcOleDbCommand.CommandText = "SELECT ny FROM rc_yj WHERE InvBegin <= ? and InvEnd >= ?"
            rcOleDbCommand.Parameters.Clear()
            rcOleDbCommand.Parameters.Add("@InvBegin", OleDbType.Date, 8).Value = dateRq
            rcOleDbCommand.Parameters.Add("@InvEnd", OleDbType.Date, 8).Value = dateRq
            rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
            If rcDataset.Tables("rc_yj") IsNot Nothing Then
                rcDataset.Tables("rc_yj").Clear()
            End If
            rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
        Catch ex As Exception
            MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
            Return "200801"
        Finally
            rcOleDbConn.Close()
        End Try
        If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
            MsgBox("没有符合条件的数据。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
            Return Today
        Else
            Return rcDataset.Tables("rc_yj").Rows(0).Item("ny")
        End If
    End Function

    'Function getArBegin(ByVal intYear As Integer, ByVal intMonth As Integer) As Date
    '    '取会计期间开始日期
    '    Dim rcOleDbDataAdpt As New OleDbDataAdapter
    '    Dim rcDataset As New DataSet
    '    '建立命令
    '    Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
    '    rcOleDbConn.Open()
    '    rcOleDbCommand.Connection = rcOleDbConn
    '    rcOleDbCommand.CommandTimeout = 300
    '    rcOleDbCommand.CommandType = CommandType.Text
    '    Try
    '        rcOleDbCommand.CommandText = "SELECT ArBegin FROM rc_yj WHERE ny = ? "
    '        rcOleDbCommand.Parameters.Clear()
    '        rcOleDbCommand.Parameters.Add("@ny", OleDbType.VarChar, 6).Value = Replace(RSet(intYear, 4) & RSet(intMonth, 2), " ", "0")
    '        rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
    '        If Not rcDataset.Tables("rc_yj") Is Nothing Then
    '            rcDataset.Tables("rc_yj").Clear()
    '        End If
    '        rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
    '    Catch ex As Exception
    '        MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
    '        Return Today
    '    Finally
    '        rcOleDbConn.Close()
    '    End Try
    '    If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
    '        MsgBox("没有符合条件的数据。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
    '        Return Today
    '    Else
    '        Return rcDataset.Tables("rc_yj").Rows(0).Item("ArBegin")
    '    End If
    'End Function

    'Function getArEnd(ByVal intYear As Integer, ByVal intMonth As Integer) As Date
    '    '取会计期间终止日期
    '    Dim rcOleDbDataAdpt As New OleDbDataAdapter
    '    Dim rcDataset As New DataSet
    '    '建立命令
    '    Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
    '    rcOleDbConn.Open()
    '    rcOleDbCommand.Connection = rcOleDbConn
    '    rcOleDbCommand.CommandTimeout = 300
    '    rcOleDbCommand.CommandType = CommandType.Text
    '    Try
    '        rcOleDbCommand.CommandText = "SELECT ArEnd FROM rc_yj WHERE ny = ? "
    '        rcOleDbCommand.Parameters.Clear()
    '        rcOleDbCommand.Parameters.Add("@ny", OleDbType.VarChar, 6).Value = Replace(RSet(intYear, 4) & RSet(intMonth, 2), " ", "0")
    '        rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
    '        If Not rcDataset.Tables("rc_yj") Is Nothing Then
    '            rcDataset.Tables("rc_yj").Clear()
    '        End If
    '        rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
    '    Catch ex As Exception
    '        MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
    '        Return Today
    '    Finally
    '        rcOleDbConn.Close()
    '    End Try
    '    If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
    '        MsgBox("没有符合条件的数据。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
    '        Return Today
    '    Else
    '        Return rcDataset.Tables("rc_yj").Rows(0).Item("ArEnd")
    '    End If
    'End Function

    'Function getArKjqj(ByVal dateRq As Date) As String
    '    '取会计期间
    '    Dim rcOleDbDataAdpt As New OleDbDataAdapter
    '    Dim rcDataset As New DataSet
    '    '表示要在数据源执行的 SQL 事务
    '    '建立命令
    '    Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
    '    rcOleDbConn.Open()
    '    rcOleDbCommand.Connection = rcOleDbConn
    '    rcOleDbCommand.CommandTimeout = 300
    '    rcOleDbCommand.CommandType = CommandType.Text
    '    Try
    '        rcOleDbCommand.CommandText = "SELECT ny FROM rc_yj WHERE ArBegin <= ? and ArEnd >= ?"
    '        rcOleDbCommand.Parameters.Clear()
    '        rcOleDbCommand.Parameters.Add("@ArBegin", OleDbType.Date, 8).Value = dateRq
    '        rcOleDbCommand.Parameters.Add("@ArEnd", OleDbType.Date, 8).Value = dateRq
    '        rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
    '        If Not rcDataset.Tables("rc_yj") Is Nothing Then
    '            rcDataset.Tables("rc_yj").Clear()
    '        End If
    '        rcOleDbDataAdpt.Fill(rcDataset, "rc_yj")
    '    Catch ex As Exception
    '        MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
    '        Return "200801"
    '    Finally
    '        rcOleDbConn.Close()
    '    End Try
    '    If rcDataset.Tables("rc_yj").Rows.Count = 0 Then
    '        MsgBox("没有符合条件的数据。请检查会计期间设置。", MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
    '        Return "200801"
    '    Else
    '        Return rcDataset.Tables("rc_yj").Rows(0).Item("ny")
    '    End If
    'End Function

    Function GetParaValue(ByVal ParaId As String, ByVal blnStrDbl As Boolean) As String
        '取参数值
        Dim rcOleDbDataAdpt As New OleDbDataAdapter
        Dim rcDataset As New DataSet
        '建立命令
        Dim rcOleDbCommand As OleDbCommand = rcOleDbConn.CreateCommand()
        Try
            rcOleDbConn.Open()
            rcOleDbCommand.Connection = rcOleDbConn
            rcOleDbCommand.CommandTimeout = 300
            rcOleDbCommand.CommandType = CommandType.Text
            rcOleDbCommand.CommandText = "SELECT * FROM rc_para WHERE paraid = ?"
            rcOleDbCommand.Parameters.Clear()
            rcOleDbCommand.Parameters.Add("@paraid", OleDbType.VarChar, 30).Value = ParaId
            rcOleDbDataAdpt.SelectCommand = rcOleDbCommand
            If rcDataset.Tables("rc_para") IsNot Nothing Then
                rcDataset.Tables("rc_para").Clear()
            End If
            rcOleDbDataAdpt.Fill(rcDataset, "rc_para")
        Catch ex As Exception
            MsgBox("程序错误。" + ex.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.Question, "提示信息")
            If blnStrDbl Then
                Return ""
            Else
                Return 0
            End If
        Finally
            rcOleDbConn.Close()
        End Try
        If rcDataset.Tables("rc_para").Rows.Count = 0 Then
            MsgBox("没有符合条件的数据。请设置" & ParaId, MsgBoxStyle.OkOnly + MsgBoxStyle.Information, "提示信息")
            If blnStrDbl Then
                Return ""
            Else
                Return 0
            End If
        Else
            If blnStrDbl Then
                Return rcDataset.Tables("rc_para").Rows(0).Item("parastrvalue")
            Else
                Return rcDataset.Tables("rc_para").Rows(0).Item("paradblvalue")
            End If
        End If
    End Function

    ''' <summary>
    ''' 获取设备码（新算法 v2）。内部已做容错，不会抛出异常。
    ''' </summary>
    Public Function GetDeviceCodeAsync() As Task(Of String)
        Return Task.Run(Function() GetDeviceCode())
    End Function

    ''' <summary>
    ''' 获取设备码（新算法 v2）。
    ''' 取值顺序：SMBIOS UUID → Windows MachineGuid → CPU/主板/BIOS/磁盘序列号组合 → 持久化 ID 文件。
    ''' 不再使用计算机名、网卡 MAC 等容易变化的项目。
    ''' </summary>
    Public Function GetDeviceCode() As String
        Dim sbLog As New StringBuilder()
        sbLog.AppendLine("==== " & Now.ToString("yyyy-MM-dd HH:mm:ss") & " 设备码(v2) ====")
        Try
            Dim strCode As String = ComputeDeviceCodeV2(sbLog)
            sbLog.AppendLine("设备码：" & strCode)
            WriteDeviceLog(sbLog)
            Return strCode
        Catch ex As Exception
            sbLog.AppendLine("异常：" & ex.ToString())
            Try
                Dim strCode As String = ComputeHash("RC3-V2|PID|" & GetPersistentDeviceId())
                sbLog.AppendLine("回退到持久化 ID：" & strCode)
                WriteDeviceLog(sbLog)
                Return strCode
            Catch ex2 As Exception
                sbLog.AppendLine("持久化 ID 失败：" & ex2.Message)
                WriteDeviceLog(sbLog)
                Return ComputeHash("RC3-V2|EMPTY|" & Environment.MachineName.ToUpper())
            End Try
        End Try
    End Function

    ''' <summary>
    ''' 旧版设备码算法，仅用于兼容已发出的许可证，不要修改其计算内容。
    ''' </summary>
    Public Function GetDeviceCodeLegacy() As String
        Dim sbLog As New StringBuilder()
        Try
            Dim parts As New List(Of String)

            ' 1. CPU ProcessorId
            parts.Add(QueryWmiFirst("SELECT ProcessorId FROM Win32_Processor", "ProcessorId", sbLog))

            ' 2. 主板序列号
            parts.Add(QueryWmiFirst("SELECT SerialNumber FROM Win32_BaseBoard", "SerialNumber", sbLog))

            ' 3. 所有物理磁盘序列号
            For Each sn As String In QueryWmiAll("SELECT SerialNumber FROM Win32_DiskDrive WHERE MediaType IS NOT NULL", "SerialNumber", sbLog)
                parts.Add(sn)
            Next

            ' 4. BIOS 序列号
            parts.Add(QueryWmiFirst("SELECT SerialNumber FROM Win32_BIOS", "SerialNumber", sbLog))

            ' 5. 所有启用网卡 MAC（排序后）
            Dim macs As List(Of String) = QueryWmiAll("SELECT MACAddress FROM Win32_NetworkAdapter WHERE NetEnabled = True", "MACAddress", sbLog)
            macs = macs.Select(Function(m) m.Replace(":", "").ToUpper()).ToList()
            macs.Sort()
            parts.AddRange(macs)

            ' 6. 计算机名
            parts.Add(Environment.MachineName.ToUpper())

            ' 过滤空值和占位符
            Dim placeholders As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From
                {"", "TO BE FILLED BY O.E.M.", "DEFAULT STRING", "NONE", "00000000", "NA", "NULL"}
            Dim valid As List(Of String) = parts.Where(Function(p) Not placeholders.Contains(p?.Trim())).ToList()

            If valid.Count >= 2 Then
                Return ComputeHash(String.Join("|", valid))
            Else
                Return ComputeHash(LegacyGetPersistentDeviceId())
            End If

        Catch ex As Exception
            Return ComputeHash(LegacyGetPersistentDeviceId())
        End Try
    End Function

    ''' <summary>
    ''' 返回所有可用于校验的设备码：新算法在前，旧算法兜底，避免老许可证失效。
    ''' </summary>
    Public Function GetDeviceCodeCandidates() As List(Of String)
        Dim result As New List(Of String)
        Try
            result.Add(GetDeviceCode())
        Catch
        End Try
        Try
            Dim strLegacy As String = GetDeviceCodeLegacy()
            If Not String.IsNullOrEmpty(strLegacy) AndAlso Not result.Contains(strLegacy) Then
                result.Add(strLegacy)
            End If
        Catch
        End Try
        Return result
    End Function

    Private Function ComputeDeviceCodeV2(log As StringBuilder) As String
        ' 1. SMBIOS UUID：最稳定，重装系统不变，换主板才变
        Dim strUuid As String = Trim(QueryWmiFirst("SELECT UUID FROM Win32_ComputerSystemProduct", "UUID", log))
        If Not IsPlaceholderValue(strUuid) Then
            log.AppendLine("来源：SMBIOS UUID")
            Return ComputeHash("RC3-V2|SMBIOS|" & strUuid.Replace("-", "").ToUpper())
        End If

        ' 2. Windows 安装 MachineGuid：WMI 不可用时仍可读取
        Dim strMachineGuid As String = GetMachineGuid()
        If Not IsPlaceholderValue(strMachineGuid) Then
            log.AppendLine("来源：MachineGuid")
            Return ComputeHash("RC3-V2|MGUID|" & strMachineGuid.ToUpper())
        End If

        ' 3. 硬件序列号组合：至少两项有效才采用，避免单项缺失导致漂移
        Dim parts As New List(Of String)
        Dim strCpu As String = Trim(QueryWmiFirst("SELECT ProcessorId FROM Win32_Processor", "ProcessorId", log))
        Dim strBoard As String = Trim(QueryWmiFirst("SELECT SerialNumber FROM Win32_BaseBoard", "SerialNumber", log))
        Dim strBios As String = Trim(QueryWmiFirst("SELECT SerialNumber FROM Win32_BIOS", "SerialNumber", log))
        Dim strDisk As String = Trim(QueryWmiFirst("SELECT SerialNumber FROM Win32_DiskDrive WHERE Index = 0", "SerialNumber", log))
        If Not IsPlaceholderValue(strCpu) Then parts.Add("CPU=" & strCpu.ToUpper())
        If Not IsPlaceholderValue(strBoard) Then parts.Add("BOARD=" & strBoard.ToUpper())
        If Not IsPlaceholderValue(strBios) Then parts.Add("BIOS=" & strBios.ToUpper())
        If Not IsPlaceholderValue(strDisk) Then parts.Add("DISK=" & strDisk.ToUpper())
        If parts.Count >= 2 Then
            log.AppendLine("来源：硬件序列号组合(" & parts.Count & "项)")
            Return ComputeHash("RC3-V2|HW|" & String.Join("|", parts))
        End If

        ' 4. 持久化 ID 文件（放在 ProgramData，所有用户共享）
        log.AppendLine("来源：持久化 ID 文件")
        Return ComputeHash("RC3-V2|PID|" & GetPersistentDeviceId())
    End Function

    Private Function GetMachineGuid() As String
        For Each view As RegistryView In New RegistryView() {RegistryView.Registry64, RegistryView.Registry32}
            Try
                Using baseKey As RegistryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view)
                    Using key As RegistryKey = baseKey.OpenSubKey("SOFTWARE\Microsoft\Cryptography")
                        If key IsNot Nothing Then
                            Dim val As Object = key.GetValue("MachineGuid")
                            If val IsNot Nothing Then
                                Dim strVal As String = val.ToString().Trim()
                                If Not String.IsNullOrEmpty(strVal) Then Return strVal
                            End If
                        End If
                    End Using
                End Using
            Catch
            End Try
        Next
        Return ""
    End Function

    Private Function IsPlaceholderValue(value As String) As Boolean
        If String.IsNullOrWhiteSpace(value) Then Return True
        Dim strVal As String = value.Trim()
        Dim placeholders As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From
            {"", "TO BE FILLED BY O.E.M.", "TO BE FILLED BY OEM", "DEFAULT STRING", "NONE", "NA", "N/A", "NULL",
             "NOT APPLICABLE", "NOT PRESENT", "NOT SETTABLE", "SYSTEM SERIAL NUMBER", "OEM", "UNKNOWN", "INVALID",
             "0", "00000000", "0000000000000000"}
        If placeholders.Contains(strVal) Then Return True
        '全 0、全 F、全 X 的 UUID（主板厂商默认值）
        Dim strBare As String = strVal.Replace("-", "").Replace(" ", "")
        If strBare.Length >= 8 AndAlso
            (strBare.All(Function(c) c = "0"c) OrElse strBare.All(Function(c) c = "F"c) OrElse strBare.All(Function(c) c = "X"c)) Then
            Return True
        End If
        'AMI 默认 UUID
        If strBare.StartsWith("03000200", StringComparison.OrdinalIgnoreCase) Then Return True
        Return False
    End Function

    Private Function QueryWmiFirst(query As String, field As String, log As StringBuilder) As String
        For Each strVal As String In QueryWmi(query, field, log)
            If Not String.IsNullOrEmpty(strVal) Then Return strVal
        Next
        Return ""
    End Function

    Private Function QueryWmiAll(query As String, field As String, log As StringBuilder) As List(Of String)
        Return QueryWmi(query, field, log)
    End Function

    Private Function QueryWmi(query As String, field As String, log As StringBuilder) As List(Of String)
        Dim result As New List(Of String)
        Try
            Dim scope As New ManagementScope("\\.\root\cimv2")
            scope.Options.Timeout = TimeSpan.FromSeconds(5)
            Dim options As New EnumerationOptions()
            options.ReturnImmediately = True
            options.Rewindable = False
            options.Timeout = TimeSpan.FromSeconds(5)
            Using searcher As New ManagementObjectSearcher(scope, New ObjectQuery(query), options)
                For Each obj As ManagementObject In searcher.Get()
                    Try
                        Dim val As Object = obj(field)
                        If val IsNot Nothing AndAlso Not DBNull.Value.Equals(val) Then
                            Dim strVal As String = val.ToString()
                            If strVal.Length > 0 Then result.Add(strVal)
                        End If
                    Catch ex As Exception
                        log.AppendLine("WMI 字段读取失败 " & field & "：" & ex.Message)
                    End Try
                Next
            End Using
            log.AppendLine("WMI OK " & query & " -> " & result.Count & " 条")
        Catch ex As Exception
            log.AppendLine("WMI 失败 " & query & "：" & ex.Message)
        End Try
        Return result
    End Function

    Private Sub WriteDeviceLog(log As StringBuilder)
        Try
            Dim strDir As String = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RC3")
            If Not IO.Directory.Exists(strDir) Then IO.Directory.CreateDirectory(strDir)
            IO.File.AppendAllText(IO.Path.Combine(strDir, "device.log"), log.ToString())
        Catch
        End Try
    End Sub

    Private Function GetPersistentDeviceId() As String
        Dim strFileName As String = "device.id"
        Dim strNewPath As String = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RC3", strFileName)
        Try
            If IO.File.Exists(strNewPath) Then
                Dim strId As String = IO.File.ReadAllText(strNewPath).Trim()
                If Not String.IsNullOrEmpty(strId) Then Return strId
            End If
        Catch
        End Try
        '兼容并迁移旧位置 %LOCALAPPDATA%\RC3\device.id
        Dim strOldPath As String = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RC3", strFileName)
        Try
            If IO.File.Exists(strOldPath) Then
                Dim strOldId As String = IO.File.ReadAllText(strOldPath).Trim()
                If Not String.IsNullOrEmpty(strOldId) Then
                    Try
                        Dim strDir As String = IO.Path.GetDirectoryName(strNewPath)
                        If Not IO.Directory.Exists(strDir) Then IO.Directory.CreateDirectory(strDir)
                        IO.File.WriteAllText(strNewPath, strOldId)
                    Catch
                    End Try
                    Return strOldId
                End If
            End If
        Catch
        End Try
        Dim strNewId As String = Guid.NewGuid().ToString("N")
        Try
            Dim strDir2 As String = IO.Path.GetDirectoryName(strNewPath)
            If Not IO.Directory.Exists(strDir2) Then IO.Directory.CreateDirectory(strDir2)
            IO.File.WriteAllText(strNewPath, strNewId)
        Catch
        End Try
        Return strNewId
    End Function

    Private Function LegacyGetPersistentDeviceId() As String
        Dim path = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RC3", "device.id")
        Dim dir = IO.Path.GetDirectoryName(path)
        If Not IO.Directory.Exists(dir) Then IO.Directory.CreateDirectory(dir)
        If IO.File.Exists(path) Then
            Return IO.File.ReadAllText(path)
        Else
            Dim guid = Guid.NewGuid().ToString("N")
            IO.File.WriteAllText(path, guid)
            Return guid
        End If
    End Function

    Private Function ComputeHash(input As String) As String
        Using sha As SHA256 = SHA256.Create()
            Dim bytes = Encoding.UTF8.GetBytes(input)
            Dim hash = sha.ComputeHash(bytes)
            Return BitConverter.ToString(hash).Replace("-", "").ToLower()
        End Using
    End Function
End Module
