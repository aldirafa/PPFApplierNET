Imports System.Globalization
Imports PPFApplierNET.Core

''' <summary>
''' Semua teks aplikasi dalam dua bahasa. Mengikuti bahasa macOS: Indonesia, atau Inggris untuk
''' bahasa lainnya. Teks dibaca saat jendela dibuat.
''' </summary>
Public NotInheritable Class Texts
    Private Sub New()
    End Sub

    Public Shared Property IsIndonesian As Boolean =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "id"

    Private Shared Function Pick(english As String, indonesian As String) As String
        Return If(IsIndonesian, indonesian, english)
    End Function

    ' --- Label dan tombol ---
    Public Shared ReadOnly Property ImageLabel As String
        Get
            Return Pick("Game image", "Image game")
        End Get
    End Property

    Public Shared ReadOnly Property PatchedImageLabel As String
        Get
            Return Pick("Patched image", "Image yang sudah di-patch")
        End Get
    End Property

    Public Shared ReadOnly Property ImagePlaceholder As String
        Get
            Return Pick("Choose or drop a .bin, .iso or .img file", "Pilih atau tarik file .bin, .iso, atau .img ke sini")
        End Get
    End Property

    Public Shared ReadOnly Property Choose As String
        Get
            Return Pick("Choose…", "Pilih…")
        End Get
    End Property

    Public Shared ReadOnly Property ChooseImage As String
        Get
            Return Pick("Choose image", "Pilih image")
        End Get
    End Property

    Public Shared ReadOnly Property PatchesLabel As String
        Get
            Return Pick("Patches", "Patch")
        End Get
    End Property

    Public Shared ReadOnly Property PatchesPlaceholder As String
        Get
            Return Pick("Add or drop .ppf files", "Tambah atau tarik file .ppf ke sini")
        End Get
    End Property

    Public Shared ReadOnly Property PatchesHint As String
        Get
            Return Pick("Applied from top to bottom. Follow the order the patch author gives.",
                        "Dipasang dari atas ke bawah. Ikuti urutan dari pembuat patch.")
        End Get
    End Property

    Public Shared ReadOnly Property Add As String
        Get
            Return Pick("Add…", "Tambah…")
        End Get
    End Property

    Public Shared ReadOnly Property AddPatches As String
        Get
            Return Pick("Add patches", "Tambah patch")
        End Get
    End Property

    Public Shared ReadOnly Property MoveUp As String
        Get
            Return Pick("Move up", "Naikkan")
        End Get
    End Property

    Public Shared ReadOnly Property MoveDown As String
        Get
            Return Pick("Move down", "Turunkan")
        End Get
    End Property

    Public Shared ReadOnly Property Remove As String
        Get
            Return Pick("Remove", "Hapus dari daftar")
        End Get
    End Property

    Public Shared ReadOnly Property NoDescription As String
        Get
            Return Pick("No description", "Tanpa deskripsi")
        End Get
    End Property

    Public Shared ReadOnly Property UndoOption As String
        Get
            Return Pick("Return a patched image to the original", "Kembalikan image yang sudah di-patch ke versi asli")
        End Get
    End Property

    Public Shared ReadOnly Property OutputLabel As String
        Get
            Return Pick("Save result as", "Simpan hasil sebagai")
        End Get
    End Property

    Public Shared ReadOnly Property OutputPlaceholder As String
        Get
            Return Pick("Filled in after you choose an image", "Terisi otomatis setelah image dipilih")
        End Get
    End Property

    Public Shared ReadOnly Property Folder As String
        Get
            Return Pick("Folder…", "Folder…")
        End Get
    End Property

    Public Shared ReadOnly Property ChooseFolder As String
        Get
            Return Pick("Choose output folder", "Pilih folder hasil")
        End Get
    End Property

    Public Shared Function InFolder(path As String) As String
        Return Pick("In folder: ", "Di folder: ") & path
    End Function

    Public Shared ReadOnly Property OriginalIsSafe As String
        Get
            Return Pick("The image you choose is never changed.", "File image yang kamu pilih tidak akan diubah.")
        End Get
    End Property

    Public Shared ReadOnly Property Apply As String
        Get
            Return Pick("Apply patch", "Pasang patch")
        End Get
    End Property

    Public Shared Function ApplyMany(count As Integer) As String
        Return Pick($"Apply {count} patches", $"Pasang {count} patch")
    End Function

    Public Shared ReadOnly Property Undo As String
        Get
            Return Pick("Return to original", "Kembalikan ke asli")
        End Get
    End Property

    Public Shared ReadOnly Property StopWork As String
        Get
            Return Pick("Stop", "Hentikan")
        End Get
    End Property

    Public Shared ReadOnly Property OpenFolder As String
        Get
            Return Pick("Open folder", "Buka folder")
        End Get
    End Property

    ' --- Dialog file ---
    Public Shared ReadOnly Property ImageFiles As String
        Get
            Return Pick("Game images", "Image game")
        End Get
    End Property

    Public Shared ReadOnly Property PatchFiles As String
        Get
            Return Pick("PPF patches", "Patch PPF")
        End Get
    End Property

    Public Shared ReadOnly Property AllFiles As String
        Get
            Return Pick("All files", "Semua file")
        End Get
    End Property

    ' --- Proses dan hasil ---
    Public Shared ReadOnly Property Copying As String
        Get
            Return Pick("Copying the image…", "Menyiapkan salinan image…")
        End Get
    End Property

    Public Shared Function Writing(percent As Double) As String
        Return Pick($"Writing changes… {percent:0}%", $"Menulis perubahan… {percent:0}%")
    End Function

    Public Shared Function Done(fileName As String) As String
        Return Pick($"Done! Saved as {fileName}", $"Selesai! Hasilnya: {fileName}")
    End Function

    ''' <summary>Keterangan tentang file .cue, atau kosong kalau tidak ada yang perlu disampaikan.</summary>
    Public Shared Function Cue(result As CueResult) As String
        Select Case result
            Case CueResult.Created
                Return Pick("A matching .cue file was created too.", "File .cue pasangannya juga dibuat.")
            Case CueResult.AlreadyExists
                Return Pick("A .cue file with that name already exists and was not changed.",
                            "File .cue dengan nama itu sudah ada dan tidak diubah.")
            Case CueResult.OtherTracksMissing
                Return Pick("No .cue file was created, because the game's other track files are not in this folder.",
                            "File .cue tidak dibuat, karena file track lain game ini tidak ada di folder hasil.")
            Case Else
                Return ""
        End Select
    End Function

    Public Shared ReadOnly Property CueFailed As String
        Get
            Return Pick("The .cue file could not be created.", "File .cue gagal dibuat.")
        End Get
    End Property

    Public Shared ReadOnly Property Stopped As String
        Get
            Return Pick("Stopped. No file was created.", "Dihentikan. Tidak ada file yang dibuat.")
        End Get
    End Property

    ' --- Peringatan ---
    Public Shared Function MismatchTitle(patchName As String) As String
        Return Pick($"{patchName} does not seem to be for this image", $"{patchName} sepertinya bukan untuk image ini")
    End Function

    Public Shared Function Mismatch(warnings As PpfWarnings, undoing As Boolean) As String
        Dim lines As New List(Of String)
        If warnings.HasFlag(PpfWarnings.SizeMismatch) Then
            lines.Add(Pick("• The image is not the size the patch expects.", "• Ukuran image beda dari yang diminta patch."))
        End If
        If warnings.HasFlag(PpfWarnings.BlockMismatch) Then
            lines.Add(If(undoing,
                Pick("• The result does not match the original game recorded in the patch.",
                     "• Hasilnya tidak cocok dengan game asli yang dicatat patch."),
                Pick("• The image content differs. It may be another version or region, or already patched.",
                     "• Isi image tidak cocok. Mungkin beda versi atau region, atau sudah di-patch.")))
        End If
        If warnings.HasFlag(PpfWarnings.WritesPastEnd) Then
            lines.Add(Pick("• The patch writes past the end of the image.", "• Patch menulis melewati akhir image."))
        End If
        Return String.Join(Environment.NewLine, lines)
    End Function

    Public Shared ReadOnly Property MismatchRisk As String
        Get
            Return Pick("If you continue, the game may not work.", "Kalau dilanjutkan, game hasilnya bisa saja tidak jalan.")
        End Get
    End Property

    Public Shared ReadOnly Property DoNotContinue As String
        Get
            Return Pick("Don't continue", "Jangan lanjut")
        End Get
    End Property

    Public Shared ReadOnly Property ContinueAnyway As String
        Get
            Return Pick("Continue anyway", "Tetap lanjutkan")
        End Get
    End Property

    ' --- Error ---
    Public Shared ReadOnly Property CueIsNotImage As String
        Get
            Return Pick("A .cue file is only a table of contents. Choose the .bin file next to it.",
                        "File .cue hanya daftar isi. Pilih file .bin pasangannya.")
        End Get
    End Property

    Public Shared Function AlreadyListed(patchName As String) As String
        Return Pick($"{patchName} is already in the list.", $"{patchName} sudah ada di daftar.")
    End Function

    Public Shared Function DamagedPatch(patchName As String) As String
        Return Pick($"{patchName} is damaged, incomplete or not a PPF patch.",
                    $"{patchName} rusak, tidak lengkap, atau bukan PPF.")
    End Function

    Public Shared ReadOnly Property OutputExists As String
        Get
            Return Pick("The output file already exists. Change its name so it is not replaced.",
                        "File hasil sudah ada. Ganti namanya dulu supaya tidak tertimpa.")
        End Get
    End Property

    Public Shared ReadOnly Property FileMissing As String
        Get
            Return Pick("A file could not be found. It may have been moved or deleted.",
                        "File tidak ditemukan. Mungkin sudah dipindah atau dihapus.")
        End Get
    End Property

    Public Shared ReadOnly Property FolderMissing As String
        Get
            Return Pick("Folder not found. Check where the result is saved.",
                        "Folder tidak ditemukan. Periksa lokasi hasilnya.")
        End Get
    End Property

    Public Shared ReadOnly Property NoPermission As String
        Get
            Return Pick("No permission to read or write there.", "Tidak ada izin membaca atau menulis di lokasi itu.")
        End Get
    End Property

    Public Shared Function FileError(detail As String) As String
        Return Pick("Could not read or write a file: ", "Gagal membaca atau menulis file: ") & detail
    End Function
End Class
