Imports System.IO
Imports System.Text

''' <summary>
''' Membaca file patch PPF 1.0, 2.0, dan 3.0. Tata letak byte dijelaskan di docs/FORMAT-PPF.md.
''' Diport dari ApplyPPF3.c karya Icarus/Paradox (dukungan big endian oleh Hu Kares).
''' </summary>
Public NotInheritable Class PpfPatch
    Implements IDisposable

    Public Const BlockLength As Integer = 1024

    Private Const FileIdBegin As String = "@BEGIN_FILE_ID.DIZ"
    Private Const FileIdEnd As String = "@END_FILE_ID.DIZ"

    Private ReadOnly _stream As Stream
    Private ReadOnly _reader As BinaryReader ' selalu little endian, sama seperti format PPF
    Private _recordsStart As Long
    Private _recordsEnd As Long

    Public ReadOnly Property Version As PpfVersion
    Public ReadOnly Property Description As String
    ''' <summary>Isi file_id.diz, atau Nothing kalau tidak ada.</summary>
    Public ReadOnly Property FileId As String
    Public ReadOnly Property ImageType As PpfImageType
    Public ReadOnly Property HasUndo As Boolean
    ''' <summary>Ukuran image yang diharapkan. Hanya ada di PPF2.</summary>
    Public ReadOnly Property ExpectedImageSize As Long?
    ''' <summary>1024 byte pembanding dari image asli, atau Nothing kalau tidak ada.</summary>
    Public ReadOnly Property ValidationBlock As Byte()

    ''' <summary>Letak blok validasi di dalam image.</summary>
    Public ReadOnly Property ValidationOffset As Long
        Get
            Return If(ImageType = PpfImageType.Gi, &H80A0L, &H9320L)
        End Get
    End Property

    Public Sub New(path As String)
        Me.New(File.OpenRead(path))
    End Sub

    ''' <summary>Stream harus bisa di-seek, dan ikut ditutup saat patch di-Dispose.</summary>
    Public Sub New(stream As Stream)
        _stream = stream
        _reader = New BinaryReader(stream, Encoding.Latin1)
        Try
            _stream.Position = 0
            If _stream.Length < 4 Then Throw New PpfFormatException("The file is not a PPF patch.")
            Select Case ReadText(4)
                Case "PPF1" : Version = PpfVersion.Ppf1
                Case "PPF2" : Version = PpfVersion.Ppf2
                Case "PPF3" : Version = PpfVersion.Ppf3
                Case Else : Throw New PpfFormatException("The file is not a PPF patch.")
            End Select

            RequireLength(56)
            _stream.Position = 6
            Description = ReadText(50).TrimEnd(ChrW(0), " "c)
            _recordsStart = 56

            If Version = PpfVersion.Ppf2 Then
                RequireLength(60 + BlockLength)
                ExpectedImageSize = _reader.ReadUInt32()
                ValidationBlock = _reader.ReadBytes(BlockLength)
                _recordsStart = 60 + BlockLength
            ElseIf Version = PpfVersion.Ppf3 Then
                RequireLength(60)
                ImageType = If(_reader.ReadByte() = 0, PpfImageType.Bin, PpfImageType.Gi)
                Dim hasBlock = _reader.ReadByte() <> 0
                HasUndo = _reader.ReadByte() <> 0
                _recordsStart = 60
                If hasBlock Then
                    RequireLength(60 + BlockLength)
                    _stream.Position = 60
                    ValidationBlock = _reader.ReadBytes(BlockLength)
                    _recordsStart = 60 + BlockLength
                End If
            End If

            _recordsEnd = _stream.Length
            If Version <> PpfVersion.Ppf1 Then FileId = ReadFileId()
        Catch
            _reader.Dispose()
            Throw
        End Try
    End Sub

    ''' <summary>Membaca record satu per satu, jadi patch besar tidak perlu dimuat ke memori.</summary>
    Public Iterator Function ReadRecords() As IEnumerable(Of PpfRecord)
        Dim offsetSize = If(Version = PpfVersion.Ppf3, 8, 4)
        Dim position = _recordsStart

        While position < _recordsEnd
            If _recordsEnd - position < offsetSize + 1 Then Throw Truncated()
            _stream.Position = position

            Dim offset As Long = If(offsetSize = 8, _reader.ReadInt64(), CLng(_reader.ReadUInt32()))
            Dim count As Integer = _reader.ReadByte()
            If offset < 0 OrElse offset > Long.MaxValue - count Then
                Throw New PpfFormatException("The patch is damaged: a record has an invalid offset.")
            End If

            Dim size = offsetSize + 1 + If(HasUndo, count * 2, count)
            If _recordsEnd - position < size Then Throw Truncated()

            Dim data = _reader.ReadBytes(count)
            Dim undoData = If(HasUndo, _reader.ReadBytes(count), Nothing)
            position += size
            Yield New PpfRecord(offset, data, undoData)
        End While
    End Function

    ''' <summary>
    ''' file_id.diz ada di ujung file: penanda awal, teks, penanda akhir, lalu panjang teks.
    ''' Panjangnya 4 byte di PPF2 dan 2 byte di PPF3.
    ''' </summary>
    Private Function ReadFileId() As String
        Dim lengthSize = If(Version = PpfVersion.Ppf2, 4, 2)
        Dim overhead = FileIdBegin.Length + FileIdEnd.Length + lengthSize
        Dim available = _stream.Length - _recordsStart - overhead
        If available < 0 Then Return Nothing

        _stream.Position = _stream.Length - lengthSize - FileIdEnd.Length
        If ReadText(FileIdEnd.Length) <> FileIdEnd Then Return Nothing

        Dim textLength As Long = If(lengthSize = 4, CLng(_reader.ReadUInt32()), CLng(_reader.ReadUInt16()))
        If textLength > available OrElse textLength > Integer.MaxValue Then
            Throw New PpfFormatException("The patch is damaged: file_id.diz has an invalid length.")
        End If

        Dim start = _stream.Length - overhead - textLength
        _stream.Position = start
        If ReadText(FileIdBegin.Length) <> FileIdBegin Then
            Throw New PpfFormatException("The patch is damaged: file_id.diz has no start marker.")
        End If

        _recordsEnd = start
        Return ReadText(CInt(textLength))
    End Function

    Private Function ReadText(count As Integer) As String
        Return Encoding.Latin1.GetString(_reader.ReadBytes(count))
    End Function

    Private Sub RequireLength(length As Long)
        If _stream.Length < length Then Throw Truncated()
    End Sub

    Private Shared Function Truncated() As PpfFormatException
        Return New PpfFormatException("The patch is damaged or incomplete: it ends in the middle of its data.")
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        _reader.Dispose()
    End Sub
End Class
