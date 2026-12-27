Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions

Public Enum CueResult
    ''' <summary>File .cue baru dibuat di sebelah hasil.</summary>
    Created
    ''' <summary>Image asli tidak punya .cue, jadi tidak ada yang bisa disalin.</summary>
    NoSource
    ''' <summary>File .cue dengan nama itu sudah ada dan tidak diubah.</summary>
    AlreadyExists
    ''' <summary>.cue juga memakai file track lain yang tidak ada di folder hasil.</summary>
    OtherTracksMissing
End Enum

''' <summary>Membuat .cue untuk hasil patch dengan menyalin .cue milik image asli.</summary>
Public Module CueSheet
    ' Contoh baris: FILE "Game (Track 1).bin" BINARY. Tanda kutip boleh tidak ada.
    Private ReadOnly FileLine As New Regex(
        "^(?<start>[ \t]*FILE[ \t]+)(?:""(?<name>[^""\r\n]*)""|(?<name>[^ \t\r\n]+))",
        RegexOptions.IgnoreCase Or RegexOptions.Multiline Or RegexOptions.CultureInvariant)

    Public Function CreateFor(imagePath As String, outputPath As String) As CueResult
        Dim imageName = Path.GetFileName(imagePath)
        Dim outputName = Path.GetFileName(outputPath)
        Dim outputFolder = Path.GetDirectoryName(Path.GetFullPath(outputPath))

        Dim source = FindSource(imagePath)
        If source Is Nothing OrElse outputName.Contains(""""c) Then Return CueResult.NoSource

        Dim target = Path.ChangeExtension(outputPath, ".cue")
        If File.Exists(target) Then Return CueResult.AlreadyExists

        Dim otherTracks = FileNames(source.Text).Where(Function(name) Not IsSameFile(name, imageName))
        If otherTracks.Any(Function(name) Not File.Exists(Path.Combine(outputFolder, name))) Then
            Return CueResult.OtherTracksMissing
        End If

        Dim text = FileLine.Replace(source.Text,
            Function(match) If(IsSameFile(match.Groups("name").Value, imageName),
                               $"{match.Groups("start").Value}""{outputName}""", match.Value))

        ' Pakai UTF-8 kalau nama baru tidak bisa ditulis dengan encoding aslinya.
        Dim encoding = source.Encoding
        If encoding.GetString(encoding.GetBytes(text)) <> text Then encoding = New UTF8Encoding(False)
        Using stream As New FileStream(target, FileMode.CreateNew, FileAccess.Write)
            stream.Write(encoding.GetBytes(text))
        End Using
        Return CueResult.Created
    End Function

    ''' <summary>.cue di folder yang sama yang menyebut image ini. Yang namanya sama didahulukan.</summary>
    Private Function FindSource(imagePath As String) As SourceCue
        Dim imageName = Path.GetFileName(imagePath)
        Dim baseName = Path.GetFileNameWithoutExtension(imagePath)
        Dim options As New EnumerationOptions With {.MatchCasing = MatchCasing.CaseInsensitive}
        Return Directory.EnumerateFiles(Path.GetDirectoryName(Path.GetFullPath(imagePath)), "*.cue", options).
            OrderBy(Function(cue) If(IsSameFile(Path.GetFileNameWithoutExtension(cue), baseName), 0, 1)).
            ThenBy(Function(cue) cue, StringComparer.Ordinal).
            Select(AddressOf Read).
            FirstOrDefault(Function(cue) FileNames(cue.Text).Any(Function(name) IsSameFile(name, imageName)))
    End Function

    Private Function FileNames(text As String) As IEnumerable(Of String)
        Return FileLine.Matches(text).Select(Function(match) match.Groups("name").Value)
    End Function

    Private Function IsSameFile(first As String, second As String) As Boolean
        ' macOS bisa menyimpan huruf beraksen dalam dua bentuk, jadi disamakan dulu.
        Return first.Normalize().Equals(second.Normalize(), StringComparison.OrdinalIgnoreCase)
    End Function

    Private Function Read(path As String) As SourceCue
        Dim bytes = File.ReadAllBytes(path)
        Try
            Dim strict As New UTF8Encoding(False, throwOnInvalidBytes:=True)
            Return New SourceCue With {.Text = strict.GetString(bytes), .Encoding = New UTF8Encoding(False)}
        Catch ex As DecoderFallbackException
            Return New SourceCue With {.Text = Encoding.Latin1.GetString(bytes), .Encoding = Encoding.Latin1}
        End Try
    End Function

    Private NotInheritable Class SourceCue
        Public Property Text As String
        Public Property Encoding As Encoding
    End Class
End Module
