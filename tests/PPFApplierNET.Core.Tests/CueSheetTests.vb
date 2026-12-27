Imports System.IO
Imports System.Text
Imports Xunit

Public Class CueSheetTests
    Private Const SingleTrack As String = "FILE ""game.img"" BINARY" & vbCrLf & "  TRACK 01 MODE2/2352" & vbCrLf & "    INDEX 01 00:00:00" & vbCrLf

    <Fact>
    Public Sub The_new_cue_names_the_output_and_keeps_the_rest()
        Using ws As New Workspace()
            WriteCue(ws, "game.cue", SingleTrack)
            Assert.Equal(CueResult.Created, CueSheet.CreateFor(ws.ImagePath, ws.OutputPath))
            Assert.Equal(SingleTrack.Replace("game.img", "game-patched.img"), ReadCue(ws, "game-patched.cue"))
            Assert.Equal(SingleTrack, ReadCue(ws, "game.cue"))
        End Using
    End Sub

    <Fact>
    Public Sub A_cue_with_another_name_is_found_by_its_content()
        Using ws As New Workspace()
            WriteCue(ws, "game.cue", SingleTrack.Replace("game.img", "other.img"))
            WriteCue(ws, "disc one.cue", "file GAME.IMG binary" & vbLf)
            Assert.Equal(CueResult.Created, CueSheet.CreateFor(ws.ImagePath, ws.OutputPath))
            Assert.Equal("file ""game-patched.img"" binary" & vbLf, ReadCue(ws, "game-patched.cue"))
        End Using
    End Sub

    <Fact>
    Public Sub Without_a_cue_nothing_is_created()
        Using ws As New Workspace()
            Assert.Equal(CueResult.NoSource, CueSheet.CreateFor(ws.ImagePath, ws.OutputPath))
            Assert.Empty(Directory.GetFiles(ws.Folder, "*.cue"))
        End Using
    End Sub

    <Fact>
    Public Sub An_existing_cue_is_never_overwritten()
        Using ws As New Workspace()
            WriteCue(ws, "game.cue", SingleTrack)
            WriteCue(ws, "game-patched.cue", "keep me")
            Assert.Equal(CueResult.AlreadyExists, CueSheet.CreateFor(ws.ImagePath, ws.OutputPath))
            Assert.Equal("keep me", ReadCue(ws, "game-patched.cue"))
        End Using
    End Sub

    <Fact>
    Public Sub Other_tracks_are_kept_when_they_can_be_found()
        Using ws As New Workspace()
            Dim text = SingleTrack & "FILE ""track 2.bin"" BINARY" & vbCrLf & "  TRACK 02 AUDIO" & vbCrLf
            WriteCue(ws, "game.cue", text)
            Assert.Equal(CueResult.OtherTracksMissing, CueSheet.CreateFor(ws.ImagePath, ws.OutputPath))

            File.WriteAllText(Path.Combine(ws.Folder, "track 2.bin"), "audio")
            Assert.Equal(CueResult.Created, CueSheet.CreateFor(ws.ImagePath, ws.OutputPath))
            Assert.Equal(text.Replace("game.img", "game-patched.img"), ReadCue(ws, "game-patched.cue"))
        End Using
    End Sub

    <Fact>
    Public Sub Text_that_is_not_utf8_survives()
        Using ws As New Workspace()
            Dim original = Encoding.Latin1.GetBytes("REM Pok" & ChrW(233) & "mon" & vbLf & SingleTrack)
            File.WriteAllBytes(Path.Combine(ws.Folder, "game.cue"), original)
            Assert.Equal(CueResult.Created, CueSheet.CreateFor(ws.ImagePath, ws.OutputPath))
            Dim created = Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(ws.Folder, "game-patched.cue")))
            Assert.StartsWith("REM Pok" & ChrW(233) & "mon", created)
        End Using
    End Sub

    Private Shared Sub WriteCue(ws As Workspace, name As String, text As String)
        File.WriteAllText(Path.Combine(ws.Folder, name), text)
    End Sub

    Private Shared Function ReadCue(ws As Workspace, name As String) As String
        Return File.ReadAllText(Path.Combine(ws.Folder, name))
    End Function
End Class
