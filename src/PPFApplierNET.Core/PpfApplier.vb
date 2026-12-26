Imports System.IO
Imports System.Threading

''' <summary>
''' Menerapkan atau membatalkan patch. Image asli tidak pernah diubah: hasilnya selalu file baru,
''' dan file itu baru muncul kalau seluruh proses berhasil.
''' </summary>
Public Module PpfApplier

    ''' <summary>Memeriksa patch dan image tanpa menulis apa pun.</summary>
    Public Function Check(imagePath As String, patchPath As String) As PpfWarnings
        Using patch As New PpfPatch(patchPath)
            Return CheckImage(imagePath, patch, Scan(patch, CancellationToken.None))
        End Using
    End Function

    ''' <param name="ignoreWarnings">True = tetap lanjut walau patch tidak cocok (jawaban "y" di versi C).</param>
    ''' <param name="progress">Menerima nilai 0 sampai 1.</param>
    Public Sub Apply(imagePath As String, patchPath As String, outputPath As String,
                     Optional ignoreWarnings As Boolean = False,
                     Optional progress As IProgress(Of Double) = Nothing,
                     Optional cancellationToken As CancellationToken = Nothing)
        Run(imagePath, patchPath, outputPath, False, ignoreWarnings, progress, cancellationToken)
    End Sub

    ''' <summary>Mengembalikan image yang sudah di-patch. Butuh PPF3 yang berisi data undo.</summary>
    Public Sub Undo(imagePath As String, patchPath As String, outputPath As String,
                    Optional ignoreWarnings As Boolean = False,
                    Optional progress As IProgress(Of Double) = Nothing,
                    Optional cancellationToken As CancellationToken = Nothing)
        Run(imagePath, patchPath, outputPath, True, ignoreWarnings, progress, cancellationToken)
    End Sub

    Private Sub Run(imagePath As String, patchPath As String, outputPath As String, isUndo As Boolean,
                    ignoreWarnings As Boolean, progress As IProgress(Of Double), token As CancellationToken)
        If File.Exists(outputPath) Then Throw New IOException($"The output file already exists: {outputPath}")

        Using patch As New PpfPatch(patchPath)
            If isUndo AndAlso Not patch.HasUndo Then
                Throw New InvalidOperationException("This patch has no undo data.")
            End If

            ' Seluruh patch dibaca dulu, jadi patch rusak ketahuan sebelum ada yang ditulis.
            Dim summary = Scan(patch, token)
            If Not isUndo Then ThrowIfMismatch(CheckImage(imagePath, patch, summary), ignoreWarnings)

            ' File sementara ditaruh di folder tujuan supaya File.Move di akhir cuma ganti nama.
            Dim fullOutput = Path.GetFullPath(outputPath)
            Dim tempPath = Path.Combine(Path.GetDirectoryName(fullOutput), $".{Guid.NewGuid():N}.ppftmp")
            Try
                File.Copy(imagePath, tempPath)
                File.SetAttributes(tempPath, File.GetAttributes(tempPath) And Not FileAttributes.ReadOnly)
                WriteRecords(patch, tempPath, isUndo, summary.Count, progress, token)

                ' Blok validasi berasal dari image asli, jadi saat undo yang dicek adalah hasilnya.
                If isUndo Then ThrowIfMismatch(CheckImage(tempPath, patch, summary), ignoreWarnings)

                token.ThrowIfCancellationRequested()
                File.Move(tempPath, fullOutput)
            Finally
                File.Delete(tempPath) ' tidak apa-apa kalau filenya sudah dipindah
            End Try
        End Using
    End Sub

    Private Sub WriteRecords(patch As PpfPatch, path As String, isUndo As Boolean, total As Long,
                             progress As IProgress(Of Double), token As CancellationToken)
        Using image As New FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None)
            Dim done As Long = 0
            Dim lastPercent As Long = -1
            For Each record In patch.ReadRecords()
                token.ThrowIfCancellationRequested()
                Dim bytes = If(isUndo, record.UndoData, record.Data)
                image.Position = record.Offset
                image.Write(bytes, 0, bytes.Length)

                done += 1
                Dim percent = done * 100 \ total
                If percent <> lastPercent Then
                    lastPercent = percent
                    progress?.Report(percent / 100)
                End If
            Next
        End Using
    End Sub

    ''' <summary>Membaca semua record: hitung jumlahnya dan cari posisi tulis paling ujung.</summary>
    Private Function Scan(patch As PpfPatch, token As CancellationToken) As (Count As Long, EndOffset As Long)
        Dim count As Long = 0
        Dim endOffset As Long = 0
        For Each record In patch.ReadRecords()
            token.ThrowIfCancellationRequested()
            count += 1
            If record.Data.Length > 0 Then endOffset = Math.Max(endOffset, record.Offset + record.Data.Length)
        Next
        If count = 0 Then Throw New PpfFormatException("The patch contains no changes.")
        Return (count, endOffset)
    End Function

    Private Function CheckImage(imagePath As String, patch As PpfPatch,
                                summary As (Count As Long, EndOffset As Long)) As PpfWarnings
        Dim warnings = PpfWarnings.None
        Using image = File.OpenRead(imagePath)
            If patch.ExpectedImageSize.HasValue AndAlso patch.ExpectedImageSize.Value <> image.Length Then
                warnings = warnings Or PpfWarnings.SizeMismatch
            End If
            If summary.EndOffset > image.Length Then warnings = warnings Or PpfWarnings.WritesPastEnd

            If patch.ValidationBlock IsNot Nothing Then
                Dim actual(PpfPatch.BlockLength - 1) As Byte
                image.Position = patch.ValidationOffset
                Dim read = image.ReadAtLeast(actual, actual.Length, throwOnEndOfStream:=False)
                If read < actual.Length OrElse Not actual.SequenceEqual(patch.ValidationBlock) Then
                    warnings = warnings Or PpfWarnings.BlockMismatch
                End If
            End If
        End Using
        Return warnings
    End Function

    Private Sub ThrowIfMismatch(warnings As PpfWarnings, ignoreWarnings As Boolean)
        If warnings <> PpfWarnings.None AndAlso Not ignoreWarnings Then Throw New PpfValidationException(warnings)
    End Sub
End Module
