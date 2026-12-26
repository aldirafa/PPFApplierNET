Imports System.ComponentModel
Imports System.IO
Imports System.Threading
Imports PPFApplierNET.Core

''' <summary>
''' Isi dan perilaku jendela utama, tanpa menyentuh kontrol apa pun supaya bisa dites.
''' MainWindow.axaml menampilkan properti di sini lewat binding.
''' </summary>
Public Class MainViewModel
    Implements INotifyPropertyChanged

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    Private _outputName As String = ""
    Private _isUndo As Boolean
    Private _cancellation As CancellationTokenSource

    Public Property ImagePath As String = ""
    Public Property PatchPath As String = ""

    Public ReadOnly Property ImageName As String
        Get
            Return Path.GetFileName(ImagePath)
        End Get
    End Property

    Public ReadOnly Property PatchName As String
        Get
            Return Path.GetFileName(PatchPath)
        End Get
    End Property

    Public Property OutputFolder As String = ""

    Public Property OutputName As String
        Get
            Return _outputName
        End Get
        Set(value As String)
            If value = _outputName Then Return
            _outputName = If(value, "")
            ClearMessages()
            Refresh()
        End Set
    End Property

    ''' <summary>Lokasi lengkap file hasil, atau kosong kalau belum bisa ditentukan.</summary>
    Public ReadOnly Property OutputPath As String
        Get
            If OutputFolder = "" OrElse OutputName.Trim() = "" Then Return ""
            Return Path.Combine(OutputFolder, OutputName.Trim())
        End Get
    End Property

    ' --- Info patch ---
    Public Property PatchTitle As String = ""
    Public Property PatchDescription As String = ""
    Public Property PatchFileId As String = ""
    Public Property CanUndo As Boolean

    ''' <summary>True = kembalikan image ke asli, False = pasang patch.</summary>
    Public Property IsUndo As Boolean
        Get
            Return _isUndo
        End Get
        Set(value As Boolean)
            If value = _isUndo Then Return
            _isUndo = value
            ClearMessages()
            SuggestOutput()
            Refresh()
        End Set
    End Property

    ' --- Proses dan hasil ---
    Public Property ProgressPercent As Double
    ''' <summary>Penyalinan image belum punya persentase, jadi progress bar bergerak terus.</summary>
    Public Property IsCopying As Boolean
    Public Property ErrorText As String = ""
    Public Property SuccessText As String = ""
    Public Property WarningText As String = ""

    Public ReadOnly Property IsBusy As Boolean
        Get
            Return _cancellation IsNot Nothing
        End Get
    End Property

    Public ReadOnly Property IsIdle As Boolean
        Get
            Return Not IsBusy
        End Get
    End Property

    Public ReadOnly Property CanStart As Boolean
        Get
            Return IsIdle AndAlso WarningText = "" AndAlso ImagePath <> "" AndAlso
                PatchTitle <> "" AndAlso OutputPath <> ""
        End Get
    End Property

    Public ReadOnly Property ImageLabel As String
        Get
            Return If(IsUndo, "Image yang sudah di-patch", "Image game")
        End Get
    End Property

    Public ReadOnly Property StartText As String
        Get
            Return If(IsUndo, "Kembalikan ke asli", "Pasang patch")
        End Get
    End Property

    Public ReadOnly Property ProgressText As String
        Get
            Return If(IsCopying, "Menyiapkan salinan image…", $"Menulis perubahan… {ProgressPercent:0}%")
        End Get
    End Property

    Public Sub SetImage(path As String)
        If IsBusy Then Return
        ClearMessages()
        If IO.Path.GetExtension(path).Equals(".cue", StringComparison.OrdinalIgnoreCase) Then
            ErrorText = "File .cue hanya daftar isi. Pilih file .bin pasangannya."
        Else
            ImagePath = path
            SuggestOutput()
        End If
        Refresh()
    End Sub

    Public Sub SetPatch(path As String)
        If IsBusy Then Return
        ClearMessages()
        PatchPath = path
        PatchTitle = ""
        PatchDescription = ""
        PatchFileId = ""
        CanUndo = False
        Try
            Using patch As New PpfPatch(path)
                PatchTitle = $"PPF {CInt(patch.Version)}.0"
                PatchDescription = If(patch.Description = "", "Tanpa deskripsi", patch.Description)
                PatchFileId = If(patch.FileId, "").Trim()
                CanUndo = patch.HasUndo
            End Using
        Catch ex As Exception When IsExpected(ex)
            ErrorText = Describe(ex)
        End Try
        If Not CanUndo Then IsUndo = False
        Refresh()
    End Sub

    ''' <summary>File yang di-drop: .ppf jadi patch, lainnya jadi image.</summary>
    Public Sub SetDroppedFile(path As String)
        If IO.Path.GetExtension(path).Equals(".ppf", StringComparison.OrdinalIgnoreCase) Then
            SetPatch(path)
        Else
            SetImage(path)
        End If
    End Sub

    Public Sub SetOutputFolder(folder As String)
        If IsBusy Then Return
        ClearMessages()
        OutputFolder = folder
        Refresh()
    End Sub

    ''' <param name="ignoreWarnings">True setelah pengguna membaca peringatan dan memilih lanjut.</param>
    Public Async Function StartAsync(Optional ignoreWarnings As Boolean = False) As Task
        If IsBusy OrElse (Not ignoreWarnings AndAlso Not CanStart) Then Return
        ClearMessages()
        Dim output = OutputPath
        If File.Exists(output) Then
            ErrorText = "File hasil sudah ada. Ganti namanya dulu supaya tidak tertimpa."
            Refresh()
            Return
        End If

        Dim source As New CancellationTokenSource()
        _cancellation = source
        IsCopying = True
        ProgressPercent = 0
        Refresh()

        ' Progress(Of T) melapor kembali ke thread UI, jadi properti aman diubah di sini.
        Dim progress As New Progress(Of Double)(
            Sub(value)
                If _cancellation IsNot source Then Return ' laporan telat setelah proses selesai
                IsCopying = False
                ProgressPercent = value * 100
                Refresh()
            End Sub)

        Try
            Dim image = ImagePath
            Dim patch = PatchPath
            Dim undoing = IsUndo
            Await Task.Run(
                Sub()
                    If undoing Then
                        PpfApplier.Undo(image, patch, output, ignoreWarnings, progress, source.Token)
                    Else
                        PpfApplier.Apply(image, patch, output, ignoreWarnings, progress, source.Token)
                    End If
                End Sub)
            SuccessText = $"Selesai! Hasilnya: {Path.GetFileName(output)}"
        Catch ex As OperationCanceledException
            ErrorText = "Dihentikan. Tidak ada file yang dibuat."
        Catch ex As PpfValidationException
            WarningText = Describe(ex.Warnings, undoing:=IsUndo)
        Catch ex As Exception When IsExpected(ex)
            ErrorText = Describe(ex)
        Finally
            _cancellation = Nothing
            source.Dispose()
        End Try
        Refresh()
    End Function

    Public Sub Cancel()
        _cancellation?.Cancel()
    End Sub

    Public Sub DismissWarning()
        WarningText = ""
        Refresh()
    End Sub

    Private Sub SuggestOutput()
        If ImagePath = "" Then Return
        OutputFolder = Path.GetDirectoryName(ImagePath)
        _outputName = SuggestName(OutputFolder)
    End Sub

    ''' <summary>Nama yang belum dipakai, misalnya "Game (patched).bin" lalu "Game (patched 2).bin".</summary>
    Private Function SuggestName(folder As String) As String
        Dim name = Path.GetFileNameWithoutExtension(ImagePath)
        Dim extension = Path.GetExtension(ImagePath)
        Dim suffix = If(IsUndo, "original", "patched")
        Dim candidate = $"{name} ({suffix}){extension}"
        Dim number = 2
        While File.Exists(Path.Combine(folder, candidate))
            candidate = $"{name} ({suffix} {number}){extension}"
            number += 1
        End While
        Return candidate
    End Function

    Private Sub ClearMessages()
        ErrorText = ""
        SuccessText = ""
        WarningText = ""
    End Sub

    ''' <summary>Nama properti kosong berarti "semua properti mungkin berubah".</summary>
    Private Sub Refresh()
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(""))
    End Sub

    ''' <summary>Hanya error yang wajar terjadi. Error lain dibiarkan supaya bug tidak tersembunyi.</summary>
    Private Shared Function IsExpected(ex As Exception) As Boolean
        Return TypeOf ex Is PpfFormatException OrElse TypeOf ex Is IOException OrElse
            TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is ArgumentException
    End Function

    Private Shared Function Describe(ex As Exception) As String
        If TypeOf ex Is PpfFormatException Then Return "File patch ini rusak, tidak lengkap, atau bukan PPF."
        If TypeOf ex Is FileNotFoundException Then Return "File tidak ditemukan. Mungkin sudah dipindah atau dihapus."
        If TypeOf ex Is DirectoryNotFoundException Then Return "Folder tidak ditemukan. Periksa lokasi hasilnya."
        If TypeOf ex Is UnauthorizedAccessException Then Return "Tidak ada izin membaca atau menulis di lokasi itu."
        Return $"Gagal membaca atau menulis file: {ex.Message}"
    End Function

    Private Shared Function Describe(warnings As PpfWarnings, undoing As Boolean) As String
        Dim lines As New List(Of String)
        If warnings.HasFlag(PpfWarnings.SizeMismatch) Then lines.Add("• Ukuran image beda dari yang diminta patch.")
        If warnings.HasFlag(PpfWarnings.BlockMismatch) Then
            lines.Add(If(undoing, "• Hasilnya tidak cocok dengan game asli yang dicatat patch.",
                         "• Isi image tidak cocok. Mungkin beda versi atau region, atau sudah di-patch."))
        End If
        If warnings.HasFlag(PpfWarnings.WritesPastEnd) Then lines.Add("• Patch menulis melewati akhir image.")
        Return String.Join(Environment.NewLine, lines)
    End Function
End Class
