Imports OpenTK
Imports OpenTK.Graphics
Imports OpenTK.Graphics.OpenGL
Imports PES6_2D.Scoreboard

Public Class Form1

    ' =============================
    ' OpenGL / SCR
    ' =============================
    Private WithEvents glControl1 As GLControl
    Private scoreboard As Scoreboard

    ' =============================
    ' Editable collections
    ' =============================
    Private Textures As New List(Of EditableTexture)
    Private Icons As New List(Of EditableIcon)
    Private Texts As New List(Of EditableText)

    ' =============================
    ' Selection / Drag / Resize
    ' =============================
    Private selectedObject As IEditable = Nothing
    Private isDragging As Boolean = False
    Private isResizing As Boolean = False
    Private lastMouseSCR As Point

    Private Enum ResizeCorner
        None
        TopLeft
        TopRight
        BottomLeft
        BottomRight
    End Enum

    Private currentResizeCorner As ResizeCorner = ResizeCorner.None
    Private Const CORNER_SIZE As Integer = 64

    ' =============================
    ' LOAD
    ' =============================
    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load


        'Dim miopd As OpdData = OpdManager.LoadOPD("c:\games\pro evolution soccer 6\kitserver\gdb\scoreboards\laliga 2018\game2d - copia.opd_000")
        'OpdManager.SaveOPD("c:\games\pro evolution soccer 6\kitserver\gdb\scoreboards\laliga 2018\game2d.opd_000", miopd)


        'Dim miopd As pes_we_opd_src.OPD.OpdData = pes_we_opd_src.OPD.OpdManager.LoadOPD("c:\games\pro evolution soccer 6\kitserver\gdb\scoreboards\laliga 2018\game2d - copia.opd_000")
        'pes_we_opd_src.OPD.OpdManager.SaveOPD("c:\games\pro evolution soccer 6\kitserver\gdb\scoreboards\laliga 2018\game2d.opd_000", miopd)

        ' ejemplo: mostrar el primer nombre de textura
        'If miopd.TextureNames.Count > 0 Then
        '    MessageBox.Show("primera textura: " & miopd.TextureNames(0))
        'End If
        'Exit Sub

        glControl1 = New GLControl(New GraphicsMode(32, 24, 0, 4))
        glControl1.Dock = DockStyle.Fill
        Me.Controls.Add(glControl1)

        glControl1.MakeCurrent()

        GL.ClearColor(0.1F, 0.1F, 0.1F, 1.0F)
        GL.Disable(EnableCap.DepthTest)
        'PES6_2D.Scoreboard.Icon
        scoreboard = File.Read("C:\Games\Pro Evolution Soccer 6\Kitserver\GDB\Scoreboards\LaLiga 2018\scoreboard.bin_000")

        BuildEditableLists()

    End Sub
    Private Sub Form1_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing

        UpdateScoreboardFromEdits()

        File.Save(scoreboard, "C:\Games\Pro Evolution Soccer 6\Kitserver\GDB\Scoreboards\LaLiga 2018\scoreboard.bin_000")

    End Sub
    ' =============================
    ' BUILD EDITABLE OBJECTS
    ' =============================
    Private Sub BuildEditableLists()

        Textures.Clear()
        Icons.Clear()
        Texts.Clear()

        For Each b In scoreboard.Blocks

            If b.Textures IsNot Nothing Then
                For Each t In b.Textures
                    Textures.Add(New EditableTexture(t))
                Next
            End If

            If b.Icons IsNot Nothing Then
                For Each ic In b.Icons
                    Icons.Add(New EditableIcon(ic))
                Next
            End If

            If b.Texts IsNot Nothing Then
                For Each tx In b.Texts
                    Texts.Add(New EditableText(tx))
                Next
            End If

        Next

    End Sub

    ' =============================
    ' RESIZE
    ' =============================
    Private Sub glControl1_Resize(sender As Object, e As EventArgs) Handles glControl1.Resize

        If Not glControl1.Context.IsCurrent Then glControl1.MakeCurrent()

        GL.Viewport(0, 0, glControl1.Width, glControl1.Height)

        GL.MatrixMode(MatrixMode.Projection)
        GL.LoadIdentity()
        GL.Ortho(-4096, 4096, 3584, -3584, -1, 1)

        GL.MatrixMode(MatrixMode.Modelview)
        GL.LoadIdentity()

    End Sub

    ' =============================
    ' PAINT
    ' =============================
    Private Sub glControl1_Paint(sender As Object, e As PaintEventArgs) Handles glControl1.Paint
        Render()
    End Sub

    ' =============================
    ' RENDER
    ' =============================
    Private Sub Render()

        GL.Clear(ClearBufferMask.ColorBufferBit)
        GL.LoadIdentity()

        DrawAxis()
        DrawObjects()

        glControl1.SwapBuffers()

    End Sub

    ' =============================
    ' AXIS
    ' =============================
    Private Sub DrawAxis()

        GL.Color3(0.3F, 0.3F, 0.3F)
        GL.Begin(BeginMode.Lines)

        GL.Vertex2(-4096, 0)
        GL.Vertex2(4096, 0)

        GL.Vertex2(0, -3584)
        GL.Vertex2(0, 3584)

        GL.End()

    End Sub

    ' =============================
    ' DRAW OBJECTS
    ' =============================
    Private Sub DrawObjects()

        For Each t In Textures
            DrawRect(t, 1.0F, 0.2F, 0.2F)
        Next

        For Each ic In Icons
            DrawRect(ic, 0.2F, 0.6F, 1.0F)
        Next

        For Each tx In Texts
            DrawRect(tx, 1.0F, 1.0F, 0.2F)
        Next

    End Sub

    Private Sub DrawRect(obj As IEditable, r As Single, g As Single, b As Single)

        GL.Color3(r, g, b)
        GL.Begin(BeginMode.LineLoop)

        GL.Vertex2(obj.PosX, obj.PosY)
        GL.Vertex2(obj.PosX + obj.Width, obj.PosY)
        GL.Vertex2(obj.PosX + obj.Width, obj.PosY + obj.Height)
        GL.Vertex2(obj.PosX, obj.PosY + obj.Height)

        GL.End()

    End Sub

    ' =============================
    ' SCREEN → SCR
    ' =============================
    Private Function ScreenToSCR(p As Point) As Point

        Dim xSCR As Integer =
        CInt((p.X / glControl1.Width) * 8192 - 4096)

        Dim ySCR As Integer =
        CInt((p.Y / glControl1.Height) * 7168 - 3584)

        Return New Point(xSCR, ySCR)

    End Function


    ' =============================
    ' MOUSE DOWN
    ' =============================
    Private Sub glControl1_MouseDown(sender As Object, e As MouseEventArgs) Handles glControl1.MouseDown

        Dim p = ScreenToSCR(e.Location)

        selectedObject = Nothing
        isDragging = False
        isResizing = False
        currentResizeCorner = ResizeCorner.None

        For i = Texts.Count - 1 To 0 Step -1
            If TrySelect(Texts(i), p) Then Exit Sub
        Next

        For i = Icons.Count - 1 To 0 Step -1
            If TrySelect(Icons(i), p) Then Exit Sub
        Next

        For i = Textures.Count - 1 To 0 Step -1
            If TrySelect(Textures(i), p) Then Exit Sub
        Next


    End Sub

    Private Function TrySelect(obj As IEditable, p As Point) As Boolean

        Dim corner = GetResizeCorner(obj, p)
        If corner <> ResizeCorner.None Then
            selectedObject = obj
            currentResizeCorner = corner
            StartDrag(p)
            isResizing = True
            Return True
        End If

        If HitTest(obj, p) Then
            selectedObject = obj
            StartDrag(p)
            Return True
        End If

        Return False

    End Function

    ' =============================
    ' MOUSE MOVE
    ' =============================
    Private Sub glControl1_MouseMove(sender As Object, e As MouseEventArgs) Handles glControl1.MouseMove

        If selectedObject Is Nothing OrElse Not isDragging Then Exit Sub

        Dim p = ScreenToSCR(e.Location)
        Dim dx = p.X - lastMouseSCR.X
        Dim dy = p.Y - lastMouseSCR.Y ' <-- NO invertir

        If isResizing Then
            ResizeObject(selectedObject, dx, dy)
        Else
            selectedObject.PosX += dx
            selectedObject.PosY += dy
        End If

        lastMouseSCR = p
        glControl1.Invalidate()

    End Sub




    ' =============================
    ' MOUSE UP
    ' =============================
    Private Sub glControl1_MouseUp(sender As Object, e As MouseEventArgs) Handles glControl1.MouseUp
        isDragging = False
        isResizing = False
        currentResizeCorner = ResizeCorner.None
    End Sub

    ' =============================
    ' HELPERS
    ' =============================
    Private Sub StartDrag(p As Point)
        isDragging = True
        lastMouseSCR = p
    End Sub

    Private Function HitTest(obj As IEditable, p As Point) As Boolean
        Return p.X >= obj.PosX AndAlso p.X <= obj.PosX + obj.Width AndAlso
               p.Y >= obj.PosY AndAlso p.Y <= obj.PosY + obj.Height
    End Function

    Private Function GetResizeCorner(obj As IEditable, p As Point) As ResizeCorner

        If Math.Abs(p.X - obj.PosX) < CORNER_SIZE AndAlso Math.Abs(p.Y - obj.PosY) < CORNER_SIZE Then
            Return ResizeCorner.TopLeft
        End If

        If Math.Abs(p.X - (obj.PosX + obj.Width)) < CORNER_SIZE AndAlso Math.Abs(p.Y - obj.PosY) < CORNER_SIZE Then
            Return ResizeCorner.TopRight
        End If

        If Math.Abs(p.X - obj.PosX) < CORNER_SIZE AndAlso Math.Abs(p.Y - (obj.PosY + obj.Height)) < CORNER_SIZE Then
            Return ResizeCorner.BottomLeft
        End If

        If Math.Abs(p.X - (obj.PosX + obj.Width)) < CORNER_SIZE AndAlso
           Math.Abs(p.Y - (obj.PosY + obj.Height)) < CORNER_SIZE Then
            Return ResizeCorner.BottomRight
        End If

        Return ResizeCorner.None

    End Function

    Private Sub ResizeObject(obj As IEditable, dx As Integer, dy As Integer)

        Select Case currentResizeCorner
            Case ResizeCorner.TopLeft
                obj.PosX += dx
                obj.PosY += dy
                obj.Width -= dx
                obj.Height -= dy

            Case ResizeCorner.TopRight
                obj.PosY += dy
                obj.Width += dx
                obj.Height -= dy

            Case ResizeCorner.BottomLeft
                obj.PosX += dx
                obj.Width -= dx
                obj.Height += dy

            Case ResizeCorner.BottomRight
                obj.Width += dx
                obj.Height += dy
        End Select

        If obj.Width < 10 Then obj.Width = 10
        If obj.Height < 10 Then obj.Height = 10

    End Sub
    Private Sub UpdateScoreboardFromEdits()
        Dim idxT As Integer = 0
        Dim idxI As Integer = 0
        Dim idxTx As Integer = 0

        For Each b In scoreboard.Blocks
            If b.Textures IsNot Nothing Then
                For i = 0 To b.Textures.Count - 1
                    Dim et = Textures(idxT)
                    b.Textures(i).PosX = et.PosX
                    b.Textures(i).PosY = et.PosY
                    b.Textures(i).Width = et.Width
                    b.Textures(i).Height = et.Height
                    idxT += 1
                Next
            End If

            If b.Icons IsNot Nothing Then
                For i = 0 To b.Icons.Count - 1
                    Dim ei = Icons(idxI)
                    b.Icons(i).PosX = ei.PosX
                    b.Icons(i).PosY = ei.PosY
                    b.Icons(i).Width = ei.Width
                    b.Icons(i).Height = ei.Height
                    idxI += 1
                Next
            End If

            If b.Texts IsNot Nothing Then
                For i = 0 To b.Texts.Count - 1
                    Dim etx = Texts(idxTx)
                    b.Texts(i).PosX = etx.PosX
                    b.Texts(i).PosY = etx.PosY
                    b.Texts(i).Width = etx.Width
                    b.Texts(i).Height = etx.Height
                    idxTx += 1
                Next
            End If
        Next
    End Sub



End Class
Public Interface IEditable
    Property PosX As Integer
    Property PosY As Integer
    Property Width As Integer
    Property Height As Integer
End Interface
Public Class EditableTexture
    Implements IEditable

    Private _t As Texture

    Public Sub New(t As Texture)
        _t = t
    End Sub

    Public Property PosX As Integer Implements IEditable.PosX
        Get
            Return _t.PosX
        End Get
        Set(value As Integer)
            _t.PosX = value
        End Set
    End Property

    Public Property PosY As Integer Implements IEditable.PosY
        Get
            Return _t.PosY
        End Get
        Set(value As Integer)
            _t.PosY = value
        End Set
    End Property

    Public Property Width As Integer Implements IEditable.Width
        Get
            Return _t.Width
        End Get
        Set(value As Integer)
            _t.Width = value
        End Set
    End Property

    Public Property Height As Integer Implements IEditable.Height
        Get
            Return _t.Height
        End Get
        Set(value As Integer)
            _t.Height = value
        End Set
    End Property
End Class
Public Class EditableIcon
    Implements IEditable

    Private _i As Icon

    Public Sub New(i As Icon)
        _i = i
    End Sub

    Public Property PosX As Integer Implements IEditable.PosX
        Get
            Return _i.PosX
        End Get
        Set(value As Integer)
            _i.PosX = value
        End Set
    End Property

    Public Property PosY As Integer Implements IEditable.PosY
        Get
            Return _i.PosY
        End Get
        Set(value As Integer)
            _i.PosY = value
        End Set
    End Property

    Public Property Width As Integer Implements IEditable.Width
        Get
            Return _i.Width
        End Get
        Set(value As Integer)
            _i.Width = value
        End Set
    End Property

    Public Property Height As Integer Implements IEditable.Height
        Get
            Return _i.Height
        End Get
        Set(value As Integer)
            _i.Height = value
        End Set
    End Property
End Class
Public Class EditableText
    Implements IEditable

    Private _t As TextItem

    Public Sub New(t As TextItem)
        _t = t
    End Sub

    Public Property PosX As Integer Implements IEditable.PosX
        Get
            Return _t.PosX
        End Get
        Set(value As Integer)
            _t.PosX = value
        End Set
    End Property

    Public Property PosY As Integer Implements IEditable.PosY
        Get
            Return _t.PosY
        End Get
        Set(value As Integer)
            _t.PosY = value
        End Set
    End Property

    Public Property Width As Integer Implements IEditable.Width
        Get
            Return _t.Width
        End Get
        Set(value As Integer)
            _t.Width = value
        End Set
    End Property

    Public Property Height As Integer Implements IEditable.Height
        Get
            Return _t.Height
        End Get
        Set(value As Integer)
            _t.Height = value
        End Set
    End Property
End Class
