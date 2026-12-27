Imports System.IO
Imports System.Threading

''' <summary>
''' Menerapkan atau membatalkan patch. Image asli tidak pernah diubah: hasilnya selalu file baru,
''' dan file itu baru muncul kalau seluruh proses berhasil.
''' </summary>
Public Module PpfApplier

    ''' <summary>Memeriksa patch dan image tanpa menulis apa pun.</summary>
    Public Function Check(imagePath As String, patchPath As String) As PpfWarnings
        Using patch = OpenPatch(patchPath, CancellationToken.None)
            Return CheckImage(imagePath, patch)
        End Using
    End Function

    ''' <param name="ignoreWarnings">True = tetap lanjut walau patch tidak cocok (jawaban "y" di versi C).</param>
    ''' <param name="progress">Menerima nilai 0 sampai 1.</param>
    Public Sub Apply(imagePath As String, patchPath As String, outputPath As String,
                     Optional ignoreWarnings As Boolean = False,
                     Optional progress As IProgress(Of Double) = Nothing,
                     Optional cancellationToken As CancellationToken = Nothing)
        Apply(imagePath, {patchPath}, outputPath, If(ignoreWarnings, {patchPath}, Array.Empty(Of String)()),
              progress, cancellationToken)
    End Sub

    ''' <summary>
    ''' Menerapkan beberapa patch berurutan menjadi satu hasil. Setiap patch harus cocok
    ''' dengan image asli atau dengan image yang sudah berisi patch-patch sebelumnya.
    ''' </summary>
    ''' <param name="acceptedPatches">Patch di daftar ini tetap dipasang walau tidak cocok.</param>
    Public Sub Apply(imagePath As String, patchPaths As IReadOnlyList(Of String), outputPath As String,
                     acceptedPatches As IEnumerable(Of String),
                     Optional progress As IProgress(Of Double) = Nothing,
                     Optional cancellationToken As CancellationToken = Nothing)
        If patchPaths.Count = 0 Then Throw New ArgumentException("At least one patch is needed.", NameOf(patchPaths))
        Dim accepted As New HashSet(Of String)(acceptedPatches)
        Dim patches As New List(Of ScannedPatch)
        Try
            ' Semua patch dibaca dulu, jadi patch rusak ketahuan sebelum ada yang ditulis.
            For Each path In patchPaths
                patches.Add(OpenPatch(path, cancellationToken))
            Next
            ThrowIfMismatch(imagePath, patches(0), accepted.Contains(patches(0).Path))

            Dim counter As New ProgressCounter(progress, patches.Sum(Function(patch) patch.RecordCount))
            WriteOutput(imagePath, outputPath, cancellationToken,
                Sub(tempPath)
                    For i = 0 To patches.Count - 1
                        ' Patch lanjutan bisa dibuat dari game asli atau dari hasil patch sebelumnya.
                        If i > 0 AndAlso CheckImage(imagePath, patches(i)) <> PpfWarnings.None Then
                            ThrowIfMismatch(tempPath, patches(i), accepted.Contains(patches(i).Path))
                        End If
                        WriteRecords(patches(i), tempPath, False, counter, cancellationToken)
                    Next
                End Sub)
        Finally
            For Each patch In patches
                patch.Dispose()
            Next
        End Try
    End Sub

    ''' <summary>Mengembalikan image yang sudah di-patch. Butuh PPF3 yang berisi data undo.</summary>
    Public Sub Undo(imagePath As String, patchPath As String, outputPath As String,
                    Optional ignoreWarnings As Boolean = False,
                    Optional progress As IProgress(Of Double) = Nothing,
                    Optional cancellationToken As CancellationToken = Nothing)
        Using patch = OpenPatch(patchPath, cancellationToken)
            If Not patch.Content.HasUndo Then Throw New InvalidOperationException("This patch has no undo data.")

            Dim counter As New ProgressCounter(progress, patch.RecordCount)
            WriteOutput(imagePath, outputPath, cancellationToken,
                Sub(tempPath)
                    WriteRecords(patch, tempPath, True, counter, cancellationToken)
                    ' Blok validasi berasal dari image asli, jadi saat undo yang dicek adalah hasilnya.
                    ThrowIfMismatch(tempPath, patch, ignoreWarnings)
                End Sub)
        End Using
    End Sub

    ''' <summary>Menyalin image ke file sementara, menjalankan perubahan, lalu memberinya nama akhir.</summary>
    Private Sub WriteOutput(imagePath As String, outputPath As String, token As CancellationToken,
                            change As Action(Of String))
        If File.Exists(outputPath) Then Throw New IOException($"The output file already exists: {outputPath}")

        ' File sementara ditaruh di folder tujuan supaya File.Move di akhir cuma ganti nama.
        Dim fullOutput = Path.GetFullPath(outputPath)
        Dim tempPath = Path.Combine(Path.GetDirectoryName(fullOutput), $".{Guid.NewGuid():N}.ppftmp")
        Try
            File.Copy(imagePath, tempPath)
            File.SetAttributes(tempPath, File.GetAttributes(tempPath) And Not FileAttributes.ReadOnly)
            change(tempPath)
            token.ThrowIfCancellationRequested()
            File.Move(tempPath, fullOutput)
        Finally
            File.Delete(tempPath) ' tidak apa-apa kalau filenya sudah dipindah
        End Try
    End Sub

    Private Sub WriteRecords(patch As ScannedPatch, path As String, isUndo As Boolean,
                             counter As ProgressCounter, token As CancellationToken)
        Using image As New FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None)
            For Each record In patch.Content.ReadRecords()
                token.ThrowIfCancellationRequested()
                Dim bytes = If(isUndo, record.UndoData, record.Data)
                image.Position = record.Offset
                image.Write(bytes, 0, bytes.Length)
                counter.Advance()
            Next
        End Using
    End Sub

    ''' <summary>Membuka patch dan membaca semua record-nya sekali untuk memastikan isinya utuh.</summary>
    Private Function OpenPatch(path As String, token As CancellationToken) As ScannedPatch
        Dim content As PpfPatch = Nothing
        Try
            content = New PpfPatch(path)
            Dim count As Long = 0
            Dim endOffset As Long = 0
            For Each record In content.ReadRecords()
                token.ThrowIfCancellationRequested()
                count += 1
                If record.Data.Length > 0 Then endOffset = Math.Max(endOffset, record.Offset + record.Data.Length)
            Next
            If count = 0 Then Throw New PpfFormatException("The patch contains no changes.")
            Return New ScannedPatch(path, content, count, endOffset)
        Catch ex As Exception
            content?.Dispose()
            Dim formatError = TryCast(ex, PpfFormatException)
            If formatError IsNot Nothing Then formatError.PatchPath = path
            Throw
        End Try
    End Function

    Private Function CheckImage(imagePath As String, patch As ScannedPatch) As PpfWarnings
        Dim warnings = PpfWarnings.None
        Dim content = patch.Content
        Using image = File.OpenRead(imagePath)
            If content.ExpectedImageSize.HasValue AndAlso content.ExpectedImageSize.Value <> image.Length Then
                warnings = warnings Or PpfWarnings.SizeMismatch
            End If
            If patch.EndOffset > image.Length Then warnings = warnings Or PpfWarnings.WritesPastEnd

            If content.ValidationBlock IsNot Nothing Then
                Dim actual(PpfPatch.BlockLength - 1) As Byte
                image.Position = content.ValidationOffset
                Dim read = image.ReadAtLeast(actual, actual.Length, throwOnEndOfStream:=False)
                If read < actual.Length OrElse Not actual.SequenceEqual(content.ValidationBlock) Then
                    warnings = warnings Or PpfWarnings.BlockMismatch
                End If
            End If
        End Using
        Return warnings
    End Function

    Private Sub ThrowIfMismatch(imagePath As String, patch As ScannedPatch, isAccepted As Boolean)
        If isAccepted Then Return
        Dim warnings = CheckImage(imagePath, patch)
        If warnings <> PpfWarnings.None Then Throw New PpfValidationException(warnings, patch.Path)
    End Sub

    Private NotInheritable Class ScannedPatch
        Implements IDisposable

        Public ReadOnly Property Path As String
        Public ReadOnly Property Content As PpfPatch
        Public ReadOnly Property RecordCount As Long
        ''' <summary>Posisi tulis paling ujung di dalam image.</summary>
        Public ReadOnly Property EndOffset As Long

        Public Sub New(path As String, content As PpfPatch, recordCount As Long, endOffset As Long)
            Me.Path = path
            Me.Content = content
            Me.RecordCount = recordCount
            Me.EndOffset = endOffset
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            Content.Dispose()
        End Sub
    End Class

    ''' <summary>Menghitung record dari semua patch, dan melapor hanya saat persentasenya berubah.</summary>
    Private NotInheritable Class ProgressCounter
        Private ReadOnly _progress As IProgress(Of Double)
        Private ReadOnly _total As Long
        Private _done As Long
        Private _lastPercent As Long = -1

        Public Sub New(progress As IProgress(Of Double), total As Long)
            _progress = progress
            _total = total
        End Sub

        Public Sub Advance()
            _done += 1
            Dim percent = _done * 100 \ _total
            If percent = _lastPercent Then Return
            _lastPercent = percent
            _progress?.Report(percent / 100)
        End Sub
    End Class
End Module
