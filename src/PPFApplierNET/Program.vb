Imports Avalonia

Public Module Program
    <STAThread>
    Public Sub Main(args As String())
        AppBuilder.Configure(Of App)().UsePlatformDetect().StartWithClassicDesktopLifetime(args)
    End Sub
End Module
