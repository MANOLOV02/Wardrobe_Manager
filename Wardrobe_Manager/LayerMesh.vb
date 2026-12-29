' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics
Imports System.Threading
Imports System.Threading.Tasks

''' <summary>Una prenda (o el cuerpo: es una mas) como la ven las cuentas de capas (GarmentTuck, OutsideVisibility): datos, sin la ventana ni la placa. Se
''' llena en el hilo del dialogo (<see cref="De"/>) y despues se usa en Tasks.</summary>
Friend NotInheritable Class LayerMesh

    Public Nombre As String
    ''' <summary>Posiciones de mundo.</summary>
    Public Pos As Vector3()
    ''' <summary>El representante del grupo de costura de cada vertice (<see cref="MeshGeometry.Soldadura"/>).</summary>
    Public Soldado As Integer()
    ''' <summary>Los triangulos de la malla, tres indices cada uno.</summary>
    Public Tris As Integer()
    ''' <summary>Cuales dibujo el render en su ultimo cuadro (sin zapeados ni segmentos ocultos); Nothing = todos.</summary>
    Public Dibujado As Boolean()
    Public Uv As Vector2()
    Public AlfaDeVertice As Single()
    ''' <summary>Por vertice, pesos por nombre de hueso; Nothing = sin pesos.</summary>
    Public Pesos As List(Of (Hueso As String, Peso As Single))()
    Public Material As LayerMaterial
    Private ReadOnly _candado As New Object
    Private _parteConTela As Single()

    ''' <summary>⛔ Una malla que todavia no paso por el render no tiene los triangulos dibujados ni el orden de dibujo: es un error del llamador.</summary>
    Public Shared Function De(malla As PreviewModel.RenderableMesh, forma As Shape_class) As LayerMesh
        If Not malla.OcclusionEvaluated Then Throw New InvalidOperationException($"'{malla.MeshData.ShapeName}' has not been drawn yet: render the model first.")
        Dim g = malla.MeshData.Meshgeometry
        Dim n = g.Vertices.Length
        Dim r As New LayerMesh With {
            .Nombre = forma.Target,
            .Pos = Array.ConvertAll(SkinningHelper.GetWorldVertices(g), Function(v) MeshGeometry.ToV3(v)),
            .Soldado = MeshGeometry.Soldadura(malla),
            .Tris = Array.ConvertAll(g.Indices, Function(i) CInt(i)),
            .Dibujado = CType(malla.DrawnTriangles?.Clone(), Boolean()),
            .Uv = New Vector2(n - 1) {},
            .AlfaDeVertice = New Single(n - 1) {},
            .Pesos = PhysicsWeightCollapseHelper.LeerPesos(forma, n),
            .Material = LayerMaterial.De(malla)}
        For v = 0 To n - 1
            If g.Uvs_Weight IsNot Nothing AndAlso v < g.Uvs_Weight.Length Then r.Uv(v) = New Vector2(g.Uvs_Weight(v).X, g.Uvs_Weight(v).Y)
            r.AlfaDeVertice(v) = If(g.VertexColors IsNot Nothing AndAlso v < g.VertexColors.Length, CSng(g.VertexColors(v).W), 1.0F)
        Next
        Return r
    End Function

    Public Function EstaDibujado(t As Integer) As Boolean
        Return Dibujado Is Nothing OrElse (t < Dibujado.Length AndAlso Dibujado(t))
    End Function

    ''' <summary>Que parte de cada cara dibuja tela, segun su textura. No depende de donde este la prenda: se cuenta una vez.</summary>
    Public Function ParteConTela(ct As CancellationToken) As Single()
        SyncLock _candado
            If _parteConTela Is Nothing Then _parteConTela = CuentaTela(ct)
            Return _parteConTela
        End SyncLock
    End Function

    Private Function CuentaTela(ct As CancellationToken) As Single()
        Dim r(Tris.Length \ 3 - 1) As Single, opciones As New ParallelOptions With {.CancellationToken = ct}
        If Material.SiempreOpaco() Then
            Array.Fill(r, 1.0F)
            Return r
        End If
        ' Con una sola alpha de vertice, que texeles se dibujan es lo mismo en toda la cara: se suman por renglon. Las que tienen los mismos, juntas.
        Dim lisas = Enumerable.Range(0, r.Length).ToLookup(Function(t) Not Material.MiraAlfaDeVertice() OrElse (AlfaDeVertice(Tris(t * 3)) = AlfaDeVertice(Tris(t * 3 + 1)) AndAlso AlfaDeVertice(Tris(t * 3)) = AlfaDeVertice(Tris(t * 3 + 2))))
        For Each grupo In lisas(True).GroupBy(Function(t) AlfaDeVertice(Tris(t * 3))).GroupBy(Function(g) New String(Array.ConvertAll(Material.CualesMuestra(g.Key), Function(x) If(x, "1"c, "0"c))))
            Dim suma = Material.SumaPorRenglon(grupo.Key, ct)
            Parallel.ForEach(grupo.SelectMany(Function(g) g).ToArray(), opciones,
                Sub(t) r(t) = If(Material.Parte(suma, Uv(Tris(t * 3)), Uv(Tris(t * 3 + 1)), Uv(Tris(t * 3 + 2)), ct), PorPuntos(t, ct)))
        Next
        Parallel.ForEach(lisas(False).ToArray(), opciones, Sub(t) r(t) = PorPuntos(t, ct))
        Return r
    End Function

    ''' <summary>La parte con tela de una cara, mirada punto por punto: su alpha de vertice cambia adentro de ella, o no ocupa lugar en la textura.</summary>
    Private Function PorPuntos(t As Integer, ct As CancellationToken) As Single
        Dim si = 0L, n = 0L, a = Tris(t * 3), b = Tris(t * 3 + 1), c = Tris(t * 3 + 2), k = Material.Texeles(Uv(a), Uv(b), Uv(c))
        For i = 0 To k - 1
            ct.ThrowIfCancellationRequested()
            For j = 0 To k - 1 - i
                Dim x = (i + 1.0F / 3.0F) / k, y = (j + 1.0F / 3.0F) / k, z = 1.0F - x - y, donde = Uv(a) * x + Uv(b) * y + Uv(c) * z
                n += 1
                If Material.Muestra(donde.X, donde.Y, AlfaDeVertice(a) * x + AlfaDeVertice(b) * y + AlfaDeVertice(c) * z) Then si += 1
            Next
        Next
        Return CSng(si / n)
    End Function

    ''' <summary>La misma prenda en otro lugar.</summary>
    Public Function Con(pos As Vector3(), dibujado As Boolean(), pesos As List(Of (Hueso As String, Peso As Single))()) As LayerMesh
        Return New LayerMesh With {.Nombre = Nombre, .Pos = pos, .Soldado = Soldado, .Tris = Tris, .Dibujado = dibujado, .Uv = Uv, .AlfaDeVertice = AlfaDeVertice, .Pesos = pesos, .Material = Material, ._parteConTela = _parteConTela}
    End Function

    ''' <summary>El producto de los dos lados de una cara: para donde mira su frente, con el largo del doble de su area.</summary>
    Public Function CaraDe(t As Integer, en As Vector3()) As Vector3
        Dim a = en(Tris(t * 3))
        Return Vector3.Cross(en(Tris(t * 3 + 1)) - a, en(Tris(t * 3 + 2)) - a)
    End Function

End Class

''' <summary>La cobertura de un material en el juego activo, para evaluarla por PUNTO. ⛔ La transparencia es de cada punto, no de la forma: decide la
''' alpha de la TEXTURA en el UV del impacto con la ley del motor (MaterialData.EngineColourCoverage). Aca no se rearma ninguna ley.</summary>
Friend NotInheritable Class LayerMaterial

    ''' <summary>False = sin material: el estado opaco liso del render (ResolveColourDepthState), tapa.</summary>
    Public TieneCobertura As Boolean
    Public Cobertura As PreviewModel.RenderableMesh.MaterialData.EngineCoverage
    ''' <summary>Solo el canal A, al tamano del archivo (en uno achicado los huecos de un encaje se promedian y desaparecen); Nothing = 1 en todos lados.</summary>
    Public Mapa As Byte()
    Public MapaW, MapaH As Integer
    ''' <summary>Su textura esta y no se pudo leer: su alfa cuenta como 1.</summary>
    Public SinLeer As Boolean
    ''' <summary>Las caras que dibuja el juego (RenderableMesh.DrawnFaces).</summary>
    Public Frente As Boolean = True
    Public Dorso As Boolean = True

    Private Shared ReadOnly _cacheAlfa As New Dictionary(Of String, (W As Integer, H As Integer, A As Byte()))(StringComparer.OrdinalIgnoreCase)

    Public Shared Function De(malla As PreviewModel.RenderableMesh) As LayerMaterial
        Dim r As New LayerMaterial
        malla.DrawnFaces(r.Frente, r.Dorso)
        Dim mat = malla.MeshData.Material
        If mat Is Nothing OrElse mat.MaterialBase Is Nothing Then Return r
        r.Cobertura = mat.EngineColourCoverage(Config_App.Current.Game = Config_App.Game_Enum.Skyrim)
        r.TieneCobertura = True
        Dim c = r.Cobertura
        ' Solo se decodifica la difusa si algun corte o el blend la leen: un proyecto de tela opaca no toca disco.
        If c.Drawn AndAlso ((c.InPrepass AndAlso c.Prepass.Test AndAlso c.Prepass.Texture) OrElse (c.Colour.Test AndAlso c.Colour.Texture) OrElse
                            ((c.Blend OrElse c.BlendSource.Test) AndAlso c.BlendSource.Texture)) Then
            Dim tex = CargarAlfa(FO4UnifiedMaterial_Class.CorrectTexturePath(mat.MaterialBase.Diffuse_or_Base_Texture), r.SinLeer)
#If DEBUG Then
            If WM_RenderExtensions.GateMutantOn("layering-unreadable-silent") Then r.SinLeer = False      ' WmMismaEscenaGate --layering [unreadable]
#End If
            r.Mapa = tex.A
            r.MapaW = tex.W
            r.MapaH = tex.H
        End If
        Return r
    End Function

    ''' <summary>Suelta las texturas leidas: la herramienta las vuelve a leer cada vez que se abre, por si cambiaron.</summary>
    Friend Shared Sub Olvida()
        SyncLock _cacheAlfa
            _cacheAlfa.Clear()
        End SyncLock
    End Sub

    Private Shared Function CargarAlfa(ruta As String, ByRef sinLeer As Boolean) As (W As Integer, H As Integer, A As Byte())
        If String.IsNullOrWhiteSpace(ruta) Then Return Nothing
        Dim clave = FaceTintInputBuilder.NormalizeDictionaryKeyWithTexturesPrefix(ruta)
        Dim r As (W As Integer, H As Integer, A As Byte()) = Nothing
        SyncLock _cacheAlfa
            If _cacheAlfa.TryGetValue(clave, r) Then Return r
        End SyncLock
        Try
            Dim loc As FilesDictionary_class.File_Location = Nothing
            If FilesDictionary_class.Dictionary.TryGetValue(clave, loc) Then
                Dim tex = FaceTintCpuCompositor.DecodeDds(loc.GetBytes())
                If tex Is Nothing Then
                    sinLeer = True
                Else
                    Dim alfa(tex.Width * tex.Height - 1) As Byte
                    For i = 0 To alfa.Length - 1
                        alfa(i) = tex.Rgba8(i * 4 + 3)
                    Next
                    If Not Array.TrueForAll(alfa, Function(x) x = 255) Then r = (tex.Width, tex.Height, alfa)
                End If
            End If
        Catch ex As Exception
            Logger.LogLazy(Function() $"[LAYERING] '{clave}' could not be decoded, its alpha counts as 1: {ex.Message}")
            sinLeer = True
            Return Nothing
        End Try
        If sinLeer Then Return Nothing
        SyncLock _cacheAlfa
            _cacheAlfa(clave) = r
        End SyncLock
        Return r
    End Function

    ''' <summary>Alpha de la difusa en (u,v): UV del motor (RestUv), direccionamiento por eje (SamplerLaw) y muestreo puntual D3D11 sobre el nivel 0. 1 si
    ''' no hay mapa (EngineDefaultTextureLaw.Rgba: A = 255).</summary>
    Private Function AlfaDeTextura(u As Single, v As Single) As Single
        If Mapa Is Nothing Then Return 1.0F
        Dim uu = u * Cobertura.UvScale.X + Cobertura.UvOffset.X
        Dim vv = v * Cobertura.UvScale.Y + Cobertura.UvOffset.Y
        ' Una coordenada que no es un numero no cae en ningun lado de la textura: como sin mapa.
        If Not (Single.IsFinite(uu) AndAlso Single.IsFinite(vv)) Then Return 1.0F
        uu = If(Cobertura.WrapU, uu - CSng(Math.Floor(uu)), Math.Min(1.0F, Math.Max(0.0F, uu)))
        vv = If(Cobertura.WrapV, vv - CSng(Math.Floor(vv)), Math.Min(1.0F, Math.Max(0.0F, vv)))
        Dim x = Math.Min(MapaW - 1, CInt(Math.Floor(uu * MapaW)))
        Dim y = Math.Min(MapaH - 1, CInt(Math.Floor(vv * MapaH)))
        Return Mapa(y * MapaW + x) / 255.0F
    End Function

    ''' <summary>Tapa del todo en cualquier punto, con cualquier orden de dibujo: no hace falta evaluarlo punto por punto.</summary>
    Public Function SiempreOpaco() As Boolean
        If Not TieneCobertura Then Return True
        Dim c = Cobertura
        Return c.Drawn AndAlso Not c.Blend AndAlso Not c.Colour.Test AndAlso Not c.BlendSource.Test AndAlso c.ColourWritesDepth AndAlso
               (Not c.InPrepass OrElse Not c.Prepass.Test) AndAlso (Not c.ColourOnPrepass OrElse c.InPrepass)
    End Function

    ''' <summary>La opacidad es 0 o 1 y la misma contra cualquiera: o corta, o escribe profundidad.</summary>
    Public Function TodoONada() As Boolean
        Return Not TieneCobertura OrElse Not Cobertura.Drawn OrElse (Not Cobertura.Blend AndAlso (Cobertura.ColourWritesDepth OrElse Cobertura.ColourOnPrepass))
    End Function

    ''' <summary>De ese lado se dibuja algo en ese punto (tape o no): ningun corte lo descarta y su mezcla no es nula.</summary>
    Public Function Muestra(u As Single, v As Single, alfaDeVertice As Single) As Boolean
        Return Not TieneCobertura OrElse (Cobertura.Drawn AndAlso MuestraCon(AlfaDeTextura(u, v), alfaDeVertice))
    End Function

    Private Function MuestraCon(a As Single, alfaDeVertice As Single) As Boolean
        Dim c = Cobertura
        If c.InPrepass AndAlso c.Prepass.Keeps(a, alfaDeVertice).GetValueOrDefault(True) Then Return True
        If c.ColourOnPrepass OrElse Not c.Colour.Keeps(a, alfaDeVertice).GetValueOrDefault(True) OrElse Not c.BlendSource.Keeps(a, alfaDeVertice).GetValueOrDefault(True) Then Return False
        Return Not c.Blend OrElse c.BlendSource.Unknown IsNot Nothing OrElse c.BlendSource.Value(a, alfaDeVertice) > 0.0F
    End Function

    ''' <summary>La alpha de cada vertice cambia lo que se dibuja.</summary>
    Public Function MiraAlfaDeVertice() As Boolean
        Return TieneCobertura AndAlso (Cobertura.Prepass.VertexAlpha OrElse Cobertura.Colour.VertexAlpha OrElse Cobertura.BlendSource.VertexAlpha)
    End Function

    ''' <summary>De cada alpha que puede traer la textura (0 a 255), si con esa alpha de vertice se dibuja.</summary>
    Public Function CualesMuestra(alfaDeVertice As Single) As Boolean()
        Return Enumerable.Range(0, 256).Select(Function(a) Not TieneCobertura OrElse (Cobertura.Drawn AndAlso MuestraCon(a / 255.0F, alfaDeVertice))).ToArray()
    End Function

    ''' <summary>De cada renglon de la textura, cuantos texeles dibujados hay antes de cada uno: con eso, los de cualquier tramo son una resta.</summary>
    ''' <param name="cuales">De cada alpha (0 a 255), '1' = se dibuja (<see cref="CualesMuestra"/>).</param>
    Public Function SumaPorRenglon(cuales As String, ct As CancellationToken) As Integer()
        ' Sin mapa, la alpha es 1 en todos lados: un solo texel.
        If Mapa Is Nothing Then Return {0, If(cuales(255) = "1"c, 1, 0)}
        Dim r((MapaW + 1) * MapaH - 1) As Integer
        Parallel.For(0, MapaH, New ParallelOptions With {.CancellationToken = ct},
            Sub(y)
                For x = 0 To MapaW - 1
                    r(y * (MapaW + 1) + x + 1) = r(y * (MapaW + 1) + x) + If(cuales(Mapa(y * MapaW + x)) = "1"c, 1, 0)
                Next
            End Sub)
        Return r
    End Function

    ''' <summary>Que parte de ese triangulo de la textura se dibuja: renglon por renglon de texeles, el tramo que cubre. Nothing = no ocupa lugar en la textura.</summary>
    Public Function Parte(suma As Integer(), a As Vector2, b As Vector2, c As Vector2, ct As CancellationToken) As Single?
        Dim ancho = If(Mapa Is Nothing, 1, MapaW), alto = If(Mapa Is Nothing, 1, MapaH)
        Dim p = {a, b, c}.Select(Function(z) New Vector2d((CDbl(z.X) * Cobertura.UvScale.X + Cobertura.UvOffset.X) * ancho, (CDbl(z.Y) * Cobertura.UvScale.Y + Cobertura.UvOffset.Y) * alto)).OrderBy(Function(z) z.Y).ToArray()
        Dim doble = Math.Abs((p(1).X - p(0).X) * (p(2).Y - p(0).Y) - (p(2).X - p(0).X) * (p(1).Y - p(0).Y))
        If Not Double.IsFinite(doble) OrElse doble = 0.0 OrElse p.Any(Function(z) Math.Max(Math.Abs(z.X), Math.Abs(z.Y)) >= Integer.MaxValue) Then Return Nothing
        Dim r = 0.0
        For lado = 0 To 1
            Dim desde = p(lado), hasta = p(lado + 1)
            If hasta.Y = desde.Y Then Continue For
            For y = CLng(Math.Floor(desde.Y)) To CLng(Math.Floor(hasta.Y))
                ct.ThrowIfCancellationRequested()
                Dim y0 = Math.Max(y, desde.Y), y1 = Math.Min(y + 1, hasta.Y)
                If y1 <= y0 Then Continue For
                Dim corto = Function(h As Double) desde.X + (hasta.X - desde.X) * ((h - desde.Y) / (hasta.Y - desde.Y)), largo = Function(h As Double) p(0).X + (p(2).X - p(0).X) * ((h - p(0).Y) / (p(2).Y - p(0).Y))
                Dim fila = CInt(If(Cobertura.WrapV, ((y Mod alto) + alto) Mod alto, Math.Clamp(y, 0L, alto - 1L))) * (ancho + 1)
                r += (y1 - y0) * Math.Abs(EnPromedio(suma, fila, ancho, largo(y0), largo(y1), ct) - EnPromedio(suma, fila, ancho, corto(y0), corto(y1), ct))
            Next
        Next
        Return CSng(Math.Min(1.0, r * 2.0 / doble))
    End Function

    ''' <summary><see cref="HastaAhi"/> en promedio, mientras el borde va parejo de un x al otro: exacto, porque adentro de cada texel crece parejo.</summary>
    Private Function EnPromedio(suma As Integer(), fila As Integer, ancho As Integer, xa As Double, xb As Double, ct As CancellationToken) As Double
        Dim x = Math.Min(xa, xb), fin = Math.Max(xa, xb), r = 0.0
        If Math.Floor(x) = Math.Floor(fin) Then Return HastaAhi(suma, fila, ancho, (x + fin) / 2.0)
        While x < fin
            ct.ThrowIfCancellationRequested()
            Dim sigue = Math.Min(fin, Math.Floor(x) + 1.0)
            r += (sigue - x) * HastaAhi(suma, fila, ancho, (x + sigue) / 2.0)
            x = sigue
        End While
        Return r / Math.Abs(xb - xa)
    End Function

    ''' <summary>Cuantos texeles dibujados hay en ese renglon entre el cero y x, repetida la textura o estirado su borde como lo hace el motor.</summary>
    Private Function HastaAhi(suma As Integer(), fila As Integer, ancho As Integer, x As Double) As Double
        Dim entero = suma(fila + ancho), vueltas = 0.0
        If Cobertura.WrapU Then
            vueltas = Math.Floor(x / ancho)
            x -= vueltas * ancho
        ElseIf x < 0.0 Then
            Return x * suma(fila + 1)
        ElseIf x > ancho Then
            Return entero + (x - ancho) * (entero - suma(fila + ancho - 1))
        End If
        Dim i = Math.Clamp(CInt(Math.Floor(x)), 0, ancho - 1)
        Return vueltas * entero + suma(fila + i) + (x - i) * (suma(fila + i + 1) - suma(fila + i))
    End Function

    ''' <summary>En cuantas partes hay que dividir un triangulo para no saltear ningun texel; nunca mas puntos que texeles tiene la textura.</summary>
    Public Function Texeles(a As Vector2, b As Vector2, c As Vector2) As Integer
        If Mapa Is Nothing Then Return 2
        Dim t = New Vector2(MapaW * Cobertura.UvScale.X, MapaH * Cobertura.UvScale.Y), largo = CDbl(Math.Max(((b - a) * t).Length, Math.Max(((c - b) * t).Length, ((a - c) * t).Length)))
        Return If(Double.IsFinite(largo), Math.Max(2, CInt(Math.Ceiling(Math.Min(largo, Math.Sqrt(2.0 * MapaW * MapaH))))), 2)
    End Function

    ''' <summary>Opacidad en un punto (0 = no tapa, 1 = tapa del todo) para lo que esta detras, compuesta por PROFUNDIDAD Y ORDEN DE DIBUJO como en el juego:
    ''' <br/>1) z-prepass: si su corte conserva el fragmento, el motor escribio esa profundidad antes de todo pase de color (FO4 0x14181FAA0 al empezar
    ''' el G-buffer; SSE slot 0x2B) y lo de atras falla el test: tapa.
    ''' <br/>2) color con profundidad EQUAL (SSE, lote opaco): dibuja solo donde su prepass escribio; si no, nada.
    ''' <br/>3) corte del pase de color y kill de su alpha de salida: el fragmento descartado no tapa.
    ''' <br/>4) sin blend: tapa si escribe profundidad o si se dibuja DESPUES de lo que tapa; antes sin escribir profundidad, no.
    ''' <br/>5) con blend: lo de atras queda multiplicado por el factor de destino (despues); antes, tapa solo si escribe profundidad.
    ''' <para>El orden es el del motor (<c>EngineCoverage.DrawsAfter</c>) contra <paramref name="objetivo"/>, mirando hacia
    ''' <paramref name="haciaLaEscena"/>; Nothing = la malla contra si misma, no hay un orden. Donde la fuente no fija el orden o hay factores que la CPU
    ''' no evalua, la opacidad que vale PARA TODO orden: la minima.</para></summary>
    Public Function Opacidad(u As Single, v As Single, alfaDeVertice As Single, objetivo As LayerMaterial, haciaLaEscena As Vector3) As Single
        If Not TieneCobertura Then Return 1.0F
        Dim c = Cobertura
        If Not c.Drawn Then Return 0.0F
        Dim a = AlfaDeTextura(u, v)
        If c.InPrepass Then
            Dim kp = c.Prepass.Keeps(a, alfaDeVertice)
            If Not kp.HasValue Then Return 0.0F
            If kp.Value Then Return 1.0F
        End If
        If c.ColourOnPrepass Then Return 0.0F
        Dim kc = c.Colour.Keeps(a, alfaDeVertice)
        If Not kc.HasValue OrElse Not kc.Value Then Return 0.0F
        Dim kb = c.BlendSource.Keeps(a, alfaDeVertice)
        If Not kb.HasValue OrElse Not kb.Value Then Return 0.0F
        Dim despuesDeEl As Boolean? = Nothing
        If objetivo IsNot Nothing AndAlso objetivo.TieneCobertura Then
            despuesDeEl = PreviewModel.RenderableMesh.MaterialData.EngineCoverage.DrawsAfter(c, objetivo.Cobertura, haciaLaEscena)
        End If
        Dim despues = despuesDeEl.HasValue AndAlso despuesDeEl.Value
        If Not c.Blend Then Return If(c.ColourWritesDepth OrElse despues, 1.0F, 0.0F)
        If despuesDeEl.HasValue AndAlso Not despues Then Return If(c.ColourWritesDepth, 1.0F, 0.0F)
        If Not despues AndAlso Not c.ColourWritesDepth Then Return 0.0F
        If c.BlendSource.Unknown IsNot Nothing Then Return 0.0F
        Dim t = c.Transmittance(c.BlendSource.Value(a, alfaDeVertice))
        Return If(t.HasValue, Math.Max(0.0F, Math.Min(1.0F, 1.0F - t.Value)), 0.0F)
    End Function

End Class
