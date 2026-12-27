Imports System.ComponentModel
Imports System.IO
Imports System.Threading
Imports PPFApplierNET.Core

''' <summary>
''' Isi dan perilaku jendela utama, tanpa menyentuh kontrol apa pun supaya bisa dites.
''' MainWindow.axaml menampilkan properti di sini lewat binding. Teksnya ada di Texts.
''' </summary>
Public Class MainViewModel
    Implements INotifyPropertyChanged

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

    Private _outputName As String = ""
    Private _isUndo As Boolean
    Private _cancellation As CancellationTokenSource
    ''' <summary>Patch yang sedang ditanyakan, dan yang sudah disetujui pengguna walau tidak cocok.</summary>
    Private _mismatchedPatch As String
    Private ReadOnly _acceptedPatches As New HashSet(Of String)

    ' --- Pilihan pengguna ---
    Public Property ImagePath As String = ""
    Public Property Patches As IReadOnlyList(Of PatchItem) = Array.Empty(Of PatchItem)()
    Public Property OutputFolder As String = ""

    Public ReadOnly Property ImageName As String
        Get
            Return Path.GetFileName(ImagePath)
        End Get
    End Property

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

    ' --- Keadaan tampilan ---
    Public ReadOnly Property HasPatches As Boolean
        Get
            Return Patches.Count > 0
        End Get
    End Property

    Public ReadOnly Property HasSeveralPatches As Boolean
        Get
            Return Patches.Count > 1
        End Get
    End Property

    ''' <summary>Undo hanya untuk satu patch yang membawa data undo.</summary>
    Public ReadOnly Property CanUndo As Boolean
        Get
            Return Patches.Count = 1 AndAlso Patches(0).HasUndo
        End Get
    End Property

    Public ReadOnly Property ImageLabel As String
        Get
            Return If(IsUndo, Texts.PatchedImageLabel, Texts.ImageLabel)
        End Get
    End Property

    Public ReadOnly Property OutputFolderText As String
        Get
            Return If(OutputFolder = "", "", Texts.InFolder(OutputFolder))
        End Get
    End Property

    Public ReadOnly Property StartText As String
        Get
            If IsUndo Then Return Texts.Undo
            Return If(HasSeveralPatches, Texts.ApplyMany(Patches.Count), Texts.Apply)
        End Get
    End Property

    Public ReadOnly Property ProgressText As String
        Get
            Return If(IsCopying, Texts.Copying, Texts.Writing(ProgressPercent))
        End Get
    End Property

    ' --- Proses dan hasil ---
    Public Property ProgressPercent As Double
    ''' <summary>Penyalinan image belum punya persentase, jadi progress bar bergerak terus.</summary>
    Public Property IsCopying As Boolean
    Public Property ErrorText As String = ""
    Public Property SuccessText As String = ""
    Public Property WarningTitle As String = ""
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
            Return IsIdle AndAlso WarningText = "" AndAlso ImagePath <> "" AndAlso HasPatches AndAlso OutputPath <> ""
        End Get
    End Property

    ' --- Memilih file ---
    Public Sub SetImage(path As String)
        If IsBusy Then Return
        ClearMessages()
        UseImage(path)
        Refresh()
    End Sub

    Public Sub AddPatches(paths As IEnumerable(Of String))
        If IsBusy Then Return
        ClearMessages()
        For Each path In paths
            AddPatch(path)
        Next
        Refresh()
    End Sub

    ''' <summary>File yang ditarik ke jendela: .ppf jadi patch, lainnya jadi image.</summary>
    Public Sub AddDroppedFiles(paths As IEnumerable(Of String))
        If IsBusy Then Return
        ClearMessages()
        For Each path In paths
            If HasExtension(path, ".ppf") Then AddPatch(path) Else UseImage(path)
        Next
        Refresh()
    End Sub

    ''' <param name="steps">-1 untuk naik, 1 untuk turun.</param>
    Public Sub MovePatch(item As PatchItem, steps As Integer)
        Dim target = item.Number - 1 + steps
        If IsBusy OrElse target < 0 OrElse target >= Patches.Count Then Return
        ClearMessages()
        Dim items = Patches.ToList()
        items.Remove(item)
        items.Insert(target, item)
        UsePatches(items)
        Refresh()
    End Sub

    Public Sub RemovePatch(item As PatchItem)
        If IsBusy Then Return
        ClearMessages()
        UsePatches(Patches.Where(Function(other) other IsNot item))
        Refresh()
    End Sub

    Public Sub SetOutputFolder(folder As String)
        If IsBusy Then Return
        ClearMessages()
        OutputFolder = folder
        Refresh()
    End Sub

    ' --- Menjalankan ---
    Public Async Function StartAsync() As Task
        If Not CanStart Then Return
        _acceptedPatches.Clear()
        Await RunAsync()
    End Function

    ''' <summary>Lanjut walau patch yang ditanyakan tidak cocok. Patch lain tetap diperiksa.</summary>
    Public Async Function ContinueAnywayAsync() As Task
        If IsBusy OrElse _mismatchedPatch Is Nothing Then Return
        _acceptedPatches.Add(_mismatchedPatch)
        Await RunAsync()
    End Function

    Private Async Function RunAsync() As Task
        Dim accepted = _acceptedPatches.ToArray()
        ClearMessages()
        _acceptedPatches.UnionWith(accepted)

        Dim output = OutputPath
        If File.Exists(output) Then
            ErrorText = Texts.OutputExists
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
            Dim paths = Patches.Select(Function(item) item.FilePath).ToArray()
            Dim undoing = IsUndo
            Dim cueText = Await Task.Run(
                Function()
                    If undoing Then
                        PpfApplier.Undo(image, paths(0), output, accepted.Contains(paths(0)), progress, source.Token)
                    Else
                        PpfApplier.Apply(image, paths, output, accepted, progress, source.Token)
                    End If
                    Return CreateCue(image, output)
                End Function)
            SuccessText = Texts.Done(Path.GetFileName(output)) & If(cueText = "", "", Environment.NewLine & cueText)
        Catch ex As OperationCanceledException
            ErrorText = Texts.Stopped
        Catch ex As PpfValidationException
            _mismatchedPatch = ex.PatchPath
            WarningTitle = Texts.MismatchTitle(Path.GetFileName(ex.PatchPath))
            WarningText = Texts.Mismatch(ex.Warnings, IsUndo)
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
        ClearMessages()
        Refresh()
    End Sub

    ''' <summary>Hasil patch sudah jadi, jadi masalah pada .cue cukup diberitahukan.</summary>
    Private Shared Function CreateCue(imagePath As String, outputPath As String) As String
        Try
            Return Texts.Cue(CueSheet.CreateFor(imagePath, outputPath))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            Return Texts.CueFailed
        End Try
    End Function

    Private Sub UseImage(path As String)
        If HasExtension(path, ".cue") Then
            AddError(Texts.CueIsNotImage)
        Else
            ImagePath = path
            SuggestOutput()
        End If
    End Sub

    Private Sub AddPatch(path As String)
        If Patches.Any(Function(item) item.FilePath = path) Then
            AddError(Texts.AlreadyListed(IO.Path.GetFileName(path)))
            Return
        End If
        Try
            UsePatches(Patches.Append(New PatchItem(path)))
        Catch ex As PpfFormatException
            AddError(Texts.DamagedPatch(IO.Path.GetFileName(path)))
        Catch ex As Exception When IsExpected(ex)
            AddError(Describe(ex))
        End Try
    End Sub

    Private Sub UsePatches(items As IEnumerable(Of PatchItem))
        ' Daftar baru setiap kali, supaya tampilannya ikut digambar ulang.
        Dim list = items.ToArray()
        For i = 0 To list.Length - 1
            list(i).Number = i + 1
            list(i).CanMoveUp = i > 0
            list(i).CanMoveDown = i < list.Length - 1
        Next
        Patches = list
        If IsUndo AndAlso Not CanUndo Then
            _isUndo = False
            SuggestOutput()
        End If
    End Sub

    Private Sub SuggestOutput()
        If ImagePath = "" Then Return
        OutputFolder = Path.GetDirectoryName(ImagePath)
        _outputName = SuggestName(OutputFolder)
    End Sub

    ''' <summary>Nama yang belum dipakai, misalnya "Game (patched).bin" lalu "Game (patched 2).bin".</summary>
    Private Function SuggestName(folder As String) As String
        Dim name = Path.GetFileNameWithoutExtension(ImagePath)
        Dim suffix = If(IsUndo, "original", "patched")
        Dim candidate = $"{name} ({suffix})"
        Dim number = 2
        While {Path.GetExtension(ImagePath), ".cue"}.Any(
            Function(extension) File.Exists(Path.Combine(folder, candidate & extension)))
            candidate = $"{name} ({suffix} {number})"
            number += 1
        End While
        Return candidate & Path.GetExtension(ImagePath)
    End Function

    Private Sub AddError(message As String)
        ErrorText = If(ErrorText = "", message, ErrorText & Environment.NewLine & message)
    End Sub

    Private Sub ClearMessages()
        ErrorText = ""
        SuccessText = ""
        WarningTitle = ""
        WarningText = ""
        _mismatchedPatch = Nothing
        _acceptedPatches.Clear()
    End Sub

    ''' <summary>Nama properti kosong berarti "semua properti mungkin berubah".</summary>
    Private Sub Refresh()
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(""))
    End Sub

    Private Shared Function HasExtension(path As String, extension As String) As Boolean
        Return IO.Path.GetExtension(path).Equals(extension, StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Hanya error yang wajar terjadi. Error lain dibiarkan supaya bug tidak tersembunyi.</summary>
    Private Shared Function IsExpected(ex As Exception) As Boolean
        Return TypeOf ex Is PpfFormatException OrElse TypeOf ex Is IOException OrElse
            TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is ArgumentException
    End Function

    Private Shared Function Describe(ex As Exception) As String
        Dim formatError = TryCast(ex, PpfFormatException)
        If formatError IsNot Nothing Then Return Texts.DamagedPatch(Path.GetFileName(formatError.PatchPath))
        If TypeOf ex Is FileNotFoundException Then Return Texts.FileMissing
        If TypeOf ex Is DirectoryNotFoundException Then Return Texts.FolderMissing
        If TypeOf ex Is UnauthorizedAccessException Then Return Texts.NoPermission
        Return Texts.FileError(ex.Message)
    End Function
End Class
