' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics
Imports System.Threading
Imports System.Threading.Tasks

''' <summary>
''' La herramienta de capas y oclusion (Layering_Form) sin su ventana. Trabaja sobre una COPIA en memoria del proyecto que se esta editando
''' (<see cref="Trabajo"/>), la dibuja en el preview que le dan, y al aceptar repite el resultado en el proyecto del editor
''' (<see cref="AplicarEn"/>). Cancelar es soltar la copia. Nada se escribe a disco: eso es el Save del editor.
'''
''' <para><b>La regla</b> (del usuario; las cuentas son de <see cref="LayeringEngine"/>): lo que asoma de una prenda a traves de otra puesta encima pasa por debajo
''' de ella, sin abrir huecos ni deformar; despues, lo que no se ve desde ningun lado se saca. Solo cambia la de abajo.</para>
'''
''' <para><b>El resultado</b>: lo tapado, en un slider zap (<see cref="NombreZap"/>) o como mascara de vertices para seguir a mano; lo que se movio, en un
''' slider Fix (<see cref="NombreFix"/>, desplazamientos en espacio local del NIF) y, si se pide, con los pesos de hueso de la prenda que lo
''' cubre. Se calcula sobre el preset elegido y SIN pose, salvo que se pida la elegida (<see cref="LayeringOptions.EnLaPose"/>).</para>
'''
''' <para><b>Los dos pesos del cuerpo</b>: un proyecto que genera los dos (GenWeights) se calcula en cada uno. Cada uno lleva su Fix (el del chico,
''' <see cref="NombreFixChico"/>); se saca solo lo que no se ve en ninguno, y los pesos de hueso, que son de la malla, van a la mitad entre los dos.</para>
'''
''' <para><b>Volver a correr</b> parte del original de cada forma que se cambia: se sacan sus datos de esos dos sliders y se devuelven los pesos que
''' tenia (<see cref="SliderSet_Class.LayeringPesosOriginales"/>, en memoria: despues de guardar y reabrir, los guardados son los originales), salvo que alguien
''' los haya cambiado despues que la herramienta: esos quedan como estan. Lo
''' que la herramienta hizo antes en las formas que ahora no se cambian queda.</para>
''' </summary>
Friend NotInheritable Class LayeringSession

    Friend Const NombreZap As String = "Layering Zap"
    ''' <summary>El unico, o el del peso grande.</summary>
    Friend Const NombreFix As String = "Layering Fix"
    Friend Const NombreFixChico As String = "Layering Fix Small"
    Friend Shared ReadOnly Nombres As String() = {NombreZap, NombreFix, NombreFixChico}

    ''' <summary>Los pesos de una forma antes de que la herramienta los tocara, y como los dejo.</summary>
    Friend NotInheritable Class PesosCopiados
        Public Antes, Escritos As ShapeSkinningData
    End Class

    ''' <summary>El papel de una prenda. Sin Cambia ni Tapa, u Oculta, no participa.</summary>
    Friend Structure Papel
        ''' <summary>Mayor = mas afuera. Las de una misma capa se tapan entre si, pero ninguna va «encima» de la otra.</summary>
        Public Capa As Integer
        Public Cambia As Boolean
        Public Tapa As Boolean
        ''' <summary>No se dibuja en la ventana: no cambia ni tapa. El proyecto no se entera.</summary>
        Public Oculta As Boolean
    End Structure

    Friend NotInheritable Class ResultadoDeForma
        Public Target As String
        Public Zap As New HashSet(Of Integer)
        ''' <summary>Los vertices que se movieron, por peso del cuerpo: desplazamiento en espacio local del NIF.</summary>
        Public Deltas As New Dictionary(Of WM_Config.SliderSize, Dictionary(Of Integer, Vector3))
        ''' <summary>Pesos nuevos de esos vertices (nombre de hueso, peso).</summary>
        Public Pesos As New Dictionary(Of Integer, List(Of (Hueso As String, Peso As Single)))
        ''' <summary>Las cuentas etapa por etapa: distinguen «se ve desde algun lado» de «el margen se lo comio», que se arreglan en lugares opuestos.</summary>
        Public TriangulosOcultos, TrasTopologia As Integer
        ''' <summary>Los triangulos que siguen asomando a la vista: no se pudieron meter.</summary>
        Public Asoman As Integer
        ''' <summary>Se llego al limite de vueltas y todavia quedaba por bajar.</summary>
        Public SeCorto As Boolean
        ''' <summary>La cuenta de como se corre la tela no cerro: puede haber quedado deformada.</summary>
        Public NoCerro As Boolean
        Friend Destinos As New Dictionary(Of WM_Config.SliderSize, Dictionary(Of Integer, Vector3))

        ''' <summary>Los vertices que se movieron, en cualquiera de los pesos del cuerpo.</summary>
        Public ReadOnly Property Movidos As New HashSet(Of Integer)
    End Class

    Public Property Trabajo As SliderSet_Class
    Public ReadOnly Property Resultados As New Dictionary(Of String, ResultadoDeForma)(StringComparer.OrdinalIgnoreCase)
    ''' <summary>Lo que el ultimo calculo no pudo saber o respeto: para decirlo, no se corrige solo.</summary>
    Public ReadOnly Property Avisos As New List(Of String)

    ''' <summary>El proyecto como estaba al abrir, para mirar el antes: se arma una sola vez, la primera que se pide (<see cref="MuestraResultado"/>), y no al abrir la
    ''' ventana. Sale de <see cref="_alAbrir"/> y de lo que <see cref="Copia"/> lee del proyecto del editor, que no cambia: la ventana es modal.</summary>
    Private _antes As SliderSet_Class
    ''' <summary>La copia que se esta viendo: <see cref="Trabajo"/> o el antes.</summary>
    Private _visto As SliderSet_Class
    Private ReadOnly _proyecto As SliderSet_Class
    ''' <summary>El proyecto como estaba al abrir la ventana: cada calculo arranca de una copia nueva de esto.</summary>
    Private ReadOnly _alAbrir As SliderSet_Class.InstantaneaDeMerge
    Private ReadOnly _preview As PreviewControl
    Private _preset As SlidersPreset_Class
    ''' <summary>Las formas que no se dibujan ni participan.</summary>
    Private _ocultas As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    ''' <summary>Las que al abrir estaban ocultas en el editor y no aca: entran ocultas, pero no se recuerdan como elegidas en esta ventana.</summary>
    Private ReadOnly _ocultasPorElEditor As HashSet(Of String)
    Private ReadOnly _peso As WM_Config.SliderSize
    Private _pose As Poses_class = Nothing
    ''' <summary>Con lo que se hizo el ultimo calculo: lo que se eligio, y el papel de cada prenda (por target de forma).</summary>
    Private _opciones As LayeringOptions
    Private _papeles As Dictionary(Of String, Papel)
    ''' <summary>Ya se dibujo una vez: la camara es la que dejo el usuario.</summary>
    Private _encuadrada As Boolean
    ''' <summary>Las formas a las que el ultimo calculo les saco lo que esta herramienta habia hecho antes: al aceptar, las mismas.</summary>
    Private _limpias As New List(Of String)

    Public Sub New(proyecto As SliderSet_Class, preset As SlidersPreset_Class, peso As WM_Config.SliderSize, preview As PreviewControl)
        For Each n In Nombres
            Dim s = proyecto.SliderConNombre(n)
            If s IsNot Nothing AndAlso Not If(n = NombreZap, s.IsZap, s.IsManoloFix) Then
                Throw New InvalidOperationException($"The project already has a slider named '{n}' that this tool did not create. Rename it first.")
            End If
        Next
        LayerMaterial.Olvida()
        _proyecto = proyecto
        _preview = preview
        _peso = peso
        PonPreset(preset)
        _ocultasPorElEditor = proyecto.Shapes.Where(Function(s) s.RenderHide AndAlso Not Recordado(s.Target).Oculta).Select(Function(s) s.Target).ToHashSet(StringComparer.OrdinalIgnoreCase)
        _alAbrir = proyecto.TomarInstantanea(normalizar:=WM_RenderExtensions.GateMutantOn("layering-open-normalizes"))
        If _alAbrir.NifBytes Is Nothing Then Throw New InvalidOperationException("The project's NIF could not be copied in memory.")
        CopiaNueva()
    End Sub

    ''' <summary>El papel que tuvo esa prenda la vez anterior; la primera, el de fabrica.</summary>
    Private Function Recordado(target As String) As Papel
        Dim papel As Papel = Nothing
        Return If(_proyecto.LayeringPapeles.TryGetValue(target, papel), papel, New Papel With {.Capa = 1, .Cambia = True, .Tapa = True})
    End Function

    ''' <summary>El papel con que una prenda entra a la ventana: el recordado, y oculta tambien si lo esta en el editor.</summary>
    Friend Function PapelAlAbrir(target As String) As Papel
        Dim papel = Recordado(target)
        papel.Oculta = papel.Oculta OrElse _ocultasPorElEditor.Contains(target)
        Return papel
    End Function

    ''' <summary>El preset elegido, menos los sliders de la herramienta: valen su default, aunque el editor los tenga en otro valor.</summary>
    Private Sub PonPreset(preset As SlidersPreset_Class)
        _preset = New SlidersPreset_Class With {.Name = preset.Name, .SetName = preset.SetName, .GroupNames = preset.GroupNames.ToList(),
            .Sliders = preset.Sliders.Where(Function(x) Not Nombres.Contains(x.Name, StringComparer.OrdinalIgnoreCase)).ToList()}
    End Sub

    ''' <summary>Otro preset: lo calculado no vale, la copia vuelve a ser la del proyecto al abrir.</summary>
    Public Function CambiaPreset(preset As SlidersPreset_Class, pose As Poses_class) As Task
        PonPreset(preset)
        Resultados.Clear()
        Avisos.Clear()
        CopiaNueva()
        MuestraMascara(False)
        Return Muestra(pose, True)
    End Function

    ''' <summary>Las formas que no se dibujan. Tampoco participan: <see cref="Candidatas"/> no da las que el preview no muestra.</summary>
    Public Sub Oculta(targets As IEnumerable(Of String))
        _ocultas = targets.ToHashSet(StringComparer.OrdinalIgnoreCase)
        PonOcultas()
        _preview.UpdateRequired = True
    End Sub

    Private Sub PonOcultas()
        For Each s In _visto.Shapes
            s.RenderHide = _ocultas.Contains(s.Target)
        Next
    End Sub

    Private Sub CopiaNueva()
        Trabajo = Copia()
        _visto = Trabajo
    End Sub

    ''' <summary>Una copia recien hecha del proyecto como estaba al abrir.</summary>
    Private Function Copia() As SliderSet_Class
        Dim nueva As New SliderSet_Class(_proyecto.ParentOSP.xml.ImportNode(_alAbrir.NodoPrevio, True), _proyecto.ParentOSP)
        If Not nueva.RestaurarDesde(_alAbrir) OrElse nueva.NIFContent?.NifShapes Is Nothing OrElse Not nueva.NIFContent.NifShapes.Any() Then
            Throw New InvalidOperationException("The project could not be copied in memory.")
        End If
        nueva.BypassDiskShapeDataLoad = True
        ' El material elegido y todavia sin guardar no esta en el NIF: viene de la forma del editor, la que esta en el mismo lugar.
        For i = 0 To Math.Min(nueva.Shapes.Count, _proyecto.Shapes.Count) - 1
            Dim suyo = _proyecto.Shapes(i).RelatedMaterial
            If suyo IsNot Nothing AndAlso Not WM_RenderExtensions.GateMutantOn("layering-material-lost") Then PonMaterial(nueva.Shapes(i), suyo.path, suyo.material?.DuplicarConEstado())
        Next
        For Each kv In _proyecto.LayeringPesosOriginales
            nueva.LayeringPesosOriginales(kv.Key) = kv.Value
        Next
        Return nueva
    End Function

    Private Shared Sub PonMaterial(forma As Shape_class, ruta As String, material As FO4UnifiedMaterial_Class)
        Dim r = forma.RelatedMaterial
        If r Is Nothing Then Return
        r.path = ruta
        r.material = material
    End Sub

    ' ─── Preview ─────────────────────────────────────────────────────────────

    ''' <summary>Dibuja la copia y espera el cuadro con las prendas (lo que leen DrawnTriangles y las coberturas): mientras el preview carga texturas no
    ''' las dibuja. La espera deja correr la ventana, que tiene sus controles apagados. <paramref name="recargar"/>: cambio la malla (los
    ''' pesos), no solo los sliders. <paramref name="medir"/>: el cuadro es para leerlo, con todas las prendas adentro. La camara queda como la tenia el
    ''' usuario; la primera vez, la del encuadre.</summary>
    Private Async Function Dibuja(recargar As Boolean, pose As Poses_class, tamano As WM_Config.SliderSize, Optional medir As Boolean = False) As Task
        Dim suya = If(_encuadrada, _preview.camera, Nothing)
        Try
            Await Cuadros(recargar, pose, tamano, medir)
            _encuadrada = True
        Finally
            If suya IsNot Nothing AndAlso Not WM_RenderExtensions.GateMutantOn("layering-camera-lost") Then
                _preview.camera = suya
                _preview.UpdateRequired = True
            End If
        End Try
    End Function

    Private Async Function Cuadros(recargar As Boolean, pose As Poses_class, tamano As WM_Config.SliderSize, medir As Boolean) As Task
        PonOcultas()
        _visto.NotifySlidersChanged()
        _preview.Model.FloorOffset = -_visto.HighHeelHeight
        _preview.Update_Render(_visto, recargar, _preset, pose, tamano, edited:=True)
        Cuadro()
        While _preview.RenderState = PreviewRenderState.Loading
            Await Task.Delay(15)
            Cuadro()
        End While
        ' Las texturas pudieron terminar de cargar despues de ese cuadro, sin las prendas que las esperaban: el que vale es el siguiente.
        If medir Then _preview.ResetCamera(True)
        Cuadro()
    End Function

    Private Sub Cuadro()
        _preview.UpdateRequired = True
        If Not _preview.DrawFrameNow() Then Throw New InvalidOperationException("The preview is not visible: the shapes could not be drawn.")
    End Sub

    Public Function Muestra(pose As Poses_class, Optional recargar As Boolean = False) As Task
        _pose = pose
        Return Dibuja(recargar, pose, _peso)
    End Function

    ''' <summary>Lo que se ve es la copia de trabajo, y no el antes.</summary>
    Public ReadOnly Property SeVeElTrabajo As Boolean
        Get
            Return _visto Is Trabajo
        End Get
    End Property

    ''' <summary>El antes o el despues.</summary>
    Public Function MuestraResultado(despues As Boolean) As Task
        ' Si la copia falla, todavia no cambio nada de lo que se ve.
        If Not despues AndAlso _antes Is Nothing Then _antes = If(WM_RenderExtensions.GateMutantOn("layering-before-from-work"), Trabajo, Copia())
        _visto = If(despues, Trabajo, _antes)
        MuestraMascara(despues)
        Return Dibuja(True, _pose, _peso)
    End Function

    ''' <summary>La mascara calculada, pintada sobre las formas de la copia; el pincel del preview (Ctrl) la retoca antes de aceptar.</summary>
    Private Sub MuestraMascara(activo As Boolean)
        Dim hay = activo AndAlso _opciones IsNot Nothing AndAlso _opciones.Tapado = LayeringOptions.LoTapado.Mascara
        _preview.AllowMask = hay
        For Each s In Trabajo.Shapes
            s.ShowMask = hay AndAlso Resultados.ContainsKey(s.Target)
        Next
    End Sub

    ''' <summary>Marca con su alambre las formas elegidas en la lista.</summary>
    Public Sub Resalta(targets As ICollection(Of String))
        For Each s In _visto.Shapes
            s.Wireframe = targets.Contains(s.Target)
        Next
        _preview.UpdateRequired = True
    End Sub

    ''' <summary>Las formas que pueden participar: las que el juego dibuja y pueden tapar (HelperShapeGate.IsOccluderCandidate, el unico predicado de WM
    ''' para eso).</summary>
    Public Function Candidatas() As List(Of Shape_class)
        Return Trabajo.Shapes.Where(Function(s) HelperShapeGate.IsOccluderCandidate(s)).ToList()
    End Function

    ''' <summary>Por que el proyecto no tiene ninguna candidata: es de otro juego (HelperShapeGate.OtherGameReason) o no hay nada a la vista.</summary>
    Public ReadOnly Property MotivoSinCandidatas As String
        Get
            Return If(Trabajo.Shapes.Select(Function(s) HelperShapeGate.OtherGameReason(s)).FirstOrDefault(Function(m) m IsNot Nothing),
                      "every shape of this project is hidden, or the game does not draw it")
        End Get
    End Property

    Public Function MallaDe(target As String) As PreviewModel.RenderableMesh
        Return _preview.Model.meshes.FirstOrDefault(
            Function(m)
                Dim s = TryCast(m.MeshData.Shape, Shape_class)
                Return s IsNot Nothing AndAlso s.ParentSliderSet Is Trabajo AndAlso String.Equals(s.Target, target, StringComparison.OrdinalIgnoreCase)
            End Function)
    End Function

    Private Shared Function FormaDe(proyecto As SliderSet_Class, target As String) As Shape_class
        Return proyecto.Shapes.FirstOrDefault(Function(x) String.Equals(x.Target, target, StringComparison.OrdinalIgnoreCase))
    End Function

    ' ─── Calculo ─────────────────────────────────────────────────────────────

    ''' <summary>Calcula y deja la copia con el resultado puesto y dibujado. En el hilo de la ventana; las cuentas van a un Task.</summary>
    ''' <param name="papeles">El de cada prenda, por target de forma.</param>
    ''' <param name="progreso">Porcentaje de las direcciones ya miradas; antes de la primera se acomodan las prendas.</param>
    Public Async Function Calcular(op As LayeringOptions, papeles As Dictionary(Of String, Papel), progreso As IProgress(Of Integer), ct As CancellationToken) As Task
        Resultados.Clear()
        Avisos.Clear()
        _opciones = op
        _papeles = papeles
        CopiaNueva()
        MuestraMascara(False)
        Dim terminado = False, tamanos = If(Trabajo.GenWeights, {WM_Config.SliderSize.Big, WM_Config.SliderSize.Small}, {_peso}), pose = If(op.EnLaPose, _pose, Nothing)
        Try
            _limpias = papeles.Where(Function(x) x.Value.Cambia AndAlso Not x.Value.Oculta).Select(Function(x) x.Key).ToList()
            Dim ajenos = VolverAlOriginal(Trabajo, _limpias), sinDibujar As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If ajenos.Count > 0 Then Avisos.Add($"The bone weights of {String.Join(", ", ajenos)} were changed after this tool copied them: they were kept as they are now.")
            Dim hechas As New List(Of List(Of LayeringEngine.Forma))
            For i = 0 To tamanos.Length - 1
                Await Dibuja(i = 0, pose, tamanos(i), medir:=True)
                If op.Meter AndAlso op.CopiarPesos AndAlso Not SkeletonInstance.Default.HasSkeleton Then Throw New InvalidOperationException("Copying bone weights needs a skeleton, and none is loaded.")
                Dim formas = Participan(), sinOrden = formas.Where(Function(f) f.Malla.Material.TieneCobertura AndAlso Not f.Malla.Material.Cobertura.OrderInputsRead).Select(Function(f) f.Malla.Nombre).ToList()
                If i = 0 AndAlso sinOrden.Count > 0 Then Avisos.Add($"The game's draw order of {String.Join(", ", sinOrden)} is not known: where it decides, it counts as not covering.")
                sinDibujar.UnionWith(Candidatas().Where(Function(s) TienePapel(s.Target) AndAlso Not SeDibujo(s.Target)).Select(Function(s) s.Target))
                Dim sinLeer = formas.Where(Function(f) f.Malla.Material.SinLeer).Select(Function(f) f.Malla.Nombre).ToList()
                If i = 0 AndAlso sinLeer.Count > 0 Then Avisos.Add($"The texture of {String.Join(", ", sinLeer)} could not be read: it counts as solid.")
                Dim ya = i
                Await Task.Run(Sub() LayeringEngine.Calcula(formas, op.Ajustes, op.Meter, op.CopiarPesos, op.Tapado <> LayeringOptions.LoTapado.Dejar,
                                                            Sub(p) progreso.Report((ya * 100 + p) \ tamanos.Length), ct))
                ct.ThrowIfCancellationRequested()
                hechas.Add(formas)
            Next
            If sinDibujar.Count > 0 Then Avisos.Add($"The preview does not draw {String.Join(", ", sinDibujar)}: left out.")
            ' De cada forma, lo suyo en cada peso del cuerpo; la que no se dibujo en alguno no tiene resultado.
            For Each f In hechas(0).Where(Function(x) x.Cambia)
                Dim suyas = hechas.Select(Function(l) l.Find(Function(x) x.Malla.Nombre.Equals(f.Malla.Nombre, StringComparison.OrdinalIgnoreCase))).ToList()
                If Not suyas.Contains(Nothing) Then Resultados(f.Malla.Nombre) = Junta(suyas, tamanos)
            Next
            Dim noCerro = Resultados.Values.Where(Function(r) r.NoCerro).Select(Function(r) r.Target).ToList()
            If noCerro.Count > 0 Then Avisos.Add($"The shape of {String.Join(", ", noCerro)} was not fully worked out: raise Passes per round, or check it.")

            Dim conPesos = Resultados.Values.Where(Function(r) r.Pesos.Count > 0).ToList()
            For Each r In conPesos
                Dim omitidos = EscribePesos(Trabajo, r.Target, r.Pesos)
                For Each v In omitidos
                    r.Pesos.Remove(v)
                Next
                If omitidos.Count > 0 Then Avisos.Add($"{omitidos.Count:N0} vertices of {r.Target} keep their own bone weights: the garment above uses bones the skeleton does not have, or the shape would pass the {EngineSkinLaw.MaxPaletteBones(Trabajo.NIFContent)} bones the game takes.")
            Next
            If conPesos.Count > 0 Then Trabajo.InvalidateAllLookupCaches()
            ' El desplazamiento local se saca con las matrices de skin de los pesos que quedan.
            For i = 0 To tamanos.Length - 1
                Await Dibuja(i = 0 AndAlso conPesos.Count > 0, pose, tamanos(i))
                For Each r In Resultados.Values
                    PasaALocal(r, tamanos(i))
                Next
            Next
            EscribeSliders(Trabajo)
            If op.Tapado = LayeringOptions.LoTapado.Mascara Then
                For Each r In Resultados.Values
                    FormaDe(Trabajo, r.Target).MaskedVertices = New HashSet(Of Integer)(r.Zap)
                Next
            End If
            MuestraMascara(True)
            terminado = True
        Finally
            ' Cancelado o con error: la copia vuelve al original, nunca a medio hacer.
            If Not terminado Then
                Resultados.Clear()
                CopiaNueva()
            End If
        End Try
        Await Dibuja(False, _pose, _peso)
    End Function

    ''' <summary>El preview la tuvo en cuenta en el cuadro: sin eso no se sabe que triangulos tiene a la vista ni como tapa.</summary>
    Private Function SeDibujo(target As String) As Boolean
        Dim m = MallaDe(target)
        Return m IsNot Nothing AndAlso m.MeshData.Meshgeometry.Vertices IsNot Nothing AndAlso m.OcclusionEvaluated
    End Function

    ''' <summary>El proyecto ya tiene algo de esta herramienta: se puede sacar aunque no se pida nada nuevo.</summary>
    Public Function HayAlgoSuyo() As Boolean
        Return _proyecto.LayeringPesosOriginales.Count > 0 OrElse Nombres.Any(Function(n) _proyecto.SliderConNombre(n) IsNot Nothing)
    End Function

    ''' <summary>Esa forma cambia, o tapa.</summary>
    Private Function TienePapel(target As String) As Boolean
        Dim suyo As Papel = Nothing
        Return _papeles.TryGetValue(target, suyo) AndAlso (suyo.Cambia OrElse suyo.Tapa)
    End Function

    ''' <summary>Las formas que participan, como estan dibujadas ahora.</summary>
    Private Function Participan() As List(Of LayeringEngine.Forma)
        Return Candidatas().Where(Function(s) TienePapel(s.Target) AndAlso SeDibujo(s.Target)).Select(
            Function(s)
                Dim suyo = _papeles(s.Target)
                Return New LayeringEngine.Forma With {.Malla = LayerMesh.De(MallaDe(s.Target), s), .Capa = suyo.Capa, .Cambia = suyo.Cambia, .Tapa = suyo.Tapa}
            End Function).ToList()
    End Function

    ''' <summary>Lo que <see cref="LayeringEngine"/> dejo en una forma en cada peso del cuerpo: lo que se saca, a donde va lo que se movio y con que pesos.</summary>
    Private Shared Function Junta(formas As List(Of LayeringEngine.Forma), tamanos As WM_Config.SliderSize()) As ResultadoDeForma
        Dim m = formas(0).Malla, r As New ResultadoDeForma With {.Target = m.Nombre, .Zap = New HashSet(Of Integer)(formas(0).Zap), .Asoman = formas.Max(Function(f) f.Asoman.Count), .SeCorto = formas.Any(Function(f) f.SeCorto), .NoCerro = formas.Any(Function(f) f.NoCerro),
            .TriangulosOcultos = formas.Min(Function(f) f.TriangulosOcultos), .TrasTopologia = formas.Min(Function(f) f.TrasTopologia)}
        ' Los pesos de hueso son de la malla, uno solo para los dos cuerpos: el promedio de lo que pide cada uno.
        For v = 0 To m.Pos.Length - 1
            Dim cual = v
            If formas.All(Function(f) f.Quedo.Pesos(cual) Is f.Malla.Pesos(cual)) Then Continue For
            r.Pesos(v) = formas.SelectMany(Function(f) f.Quedo.Pesos(cual)).GroupBy(Function(x) x.Hueso, StringComparer.OrdinalIgnoreCase).
                Select(Function(g) (g.Key, g.Sum(Function(x) x.Peso) / formas.Count)).ToList()
        Next
        For i = 0 To formas.Count - 1
            Dim f = formas(i)
            r.Zap.IntersectWith(f.Zap)
            r.Movidos.UnionWith(Enumerable.Range(0, m.Pos.Length).Where(Function(v) f.Quedo.Pos(v) <> f.Malla.Pos(v)))
            ' Tambien los que solo cambian de pesos (se movieron en el otro cuerpo): con los nuevos tienen que quedar donde estaban.
            r.Destinos(tamanos(i)) = Enumerable.Range(0, m.Pos.Length).Where(Function(v) f.Quedo.Pos(v) <> f.Malla.Pos(v) OrElse r.Pesos.ContainsKey(v)).ToDictionary(Function(v) v, Function(v) f.Quedo.Pos(v))
        Next
        Return r
    End Function

    ''' <summary>Del destino en mundo al desplazamiento local: el mundo es lineal en la posicion local (p = v * M), con M la matriz de skin que el vertice
    ''' tiene ahora. La copia esta dibujada sin ningun Fix de la herramienta.</summary>
    Private Sub PasaALocal(r As ResultadoDeForma, tamano As WM_Config.SliderSize)
        Dim geo = MallaDe(r.Target).MeshData.Meshgeometry, deltas As New Dictionary(Of Integer, Vector3)
        SkinningHelper.GetWorldVertices(geo)      ' rellena PerVertexSkinMatrix si estaba vencida
        For Each kv In r.Destinos(tamano)
            Dim f = geo.PerVertexSkinMatrix(kv.Key)
            Dim d As New Matrix4d(f.M11, f.M12, f.M13, 0.0, f.M21, f.M22, f.M23, 0.0, f.M31, f.M32, f.M33, 0.0, f.M41, f.M42, f.M43, 1.0)
            deltas(kv.Key) = ToV3(Vector3d.TransformPosition(New Vector3d(kv.Value.X, kv.Value.Y, kv.Value.Z), Matrix4d.Invert(d)) - geo.Vertices(kv.Key))
        Next
        r.Deltas(tamano) = deltas
    End Sub

    ' ─── Escritura en un proyecto (la copia, o el del editor al aceptar) ──────

    ''' <summary>El resultado fallo al ponerse y el proyecto tampoco pudo volver a como estaba: el del editor no sirve mas.</summary>
    Friend NotInheritable Class ProyectoSinRestaurarException
        Inherits InvalidOperationException
        Public Sub New(motivo As Exception)
            MyBase.New(motivo.Message, motivo)
        End Sub
    End Class

    ''' <summary>Pone el resultado en el proyecto del editor, en memoria. Todo o nada: si algo falla, el proyecto vuelve a como estaba (si ni eso se
    ''' pudo, <see cref="ProyectoSinRestaurarException"/>).</summary>
    Public Sub AplicarEn(proyecto As SliderSet_Class)
        Dim antes = proyecto.TomarInstantanea(normalizar:=False), viejas = proyecto.Shapes.ToList(), materiales = viejas.Select(Function(s) (Ruta:=s.RelatedMaterial?.path, Suyo:=s.RelatedMaterial?.material)).ToList(), mascaras = proyecto.Shapes.ToDictionary(Function(s) s, Function(s) s.MaskedVertices.ToList())
        Dim porTarget = mascaras.GroupBy(Function(x) x.Key.Target, StringComparer.OrdinalIgnoreCase).ToDictionary(Function(g) g.Key, Function(g) g.First().Value, StringComparer.OrdinalIgnoreCase)
        Dim pesos = proyecto.LayeringPesosOriginales.ToList()
        If antes.NifBytes Is Nothing Then Throw New InvalidOperationException("The project's NIF could not be copied in memory, so nothing was changed.")
        Try
            Aplica(proyecto)
        Catch ex As Exception
            If Not proyecto.RestaurarDesde(antes) Then Throw New ProyectoSinRestaurarException(ex)
            For i = 0 To Math.Min(proyecto.Shapes.Count, materiales.Count) - 1
                If materiales(i).Suyo IsNot Nothing Then PonMaterial(proyecto.Shapes(i), materiales(i).Ruta, materiales(i).Suyo)
            Next
            proyecto.LayeringPesosOriginales.Clear()
            For Each kv In pesos
                proyecto.LayeringPesosOriginales(kv.Key) = kv.Value
            Next
            For Each s In proyecto.Shapes.Where(Function(x) porTarget.ContainsKey(x.Target))
                s.MaskedVertices = New HashSet(Of Integer)(porTarget(s.Target))
                ComoSeVeia(viejas.First(Function(x) String.Equals(x.Target, s.Target, StringComparison.OrdinalIgnoreCase)), s)
            Next
            Throw
        End Try
    End Sub

    ''' <summary>La forma releida se ve como la que habia: con lo que el usuario le puso en el panel del editor.</summary>
    Private Shared Sub ComoSeVeia(antes As Shape_class, ahora As Shape_class)
        ahora.ShowTexture = antes.ShowTexture
        ahora.ShowMask = antes.ShowMask
        ahora.ShowWeight = antes.ShowWeight
        ahora.ShowVertexColor = antes.ShowVertexColor
        ahora.RenderHide = antes.RenderHide
        ahora.ApplyZaps = antes.ApplyZaps
        ahora.Wireframe = antes.Wireframe
        ahora.Wirecolor = antes.Wirecolor
        ahora.WireAlpha = antes.WireAlpha
        ahora.TintColor = antes.TintColor
    End Sub

    Private Sub Aplica(proyecto As SliderSet_Class)
        VolverAlOriginal(proyecto, _limpias)
#If DEBUG Then
        ' WmMismaEscenaGate --mode repeated-names [layers fail]: a result that fails with the project already changed.
        If WM_RenderExtensions.GateMutantOn("layering-apply-fails") OrElse WM_RenderExtensions.GateMutantOn("layering-restore-fails") Then
            EscribeSliders(proyecto)
            Throw New InvalidOperationException("the gate's failure")
        End If
#End If
        For Each r In Resultados.Values
            If r.Pesos.Count > 0 AndAlso EscribePesos(proyecto, r.Target, r.Pesos).Count > 0 Then
                Throw New InvalidOperationException($"The bone weights of '{r.Target}' could not be written.")
            End If
        Next
        EscribeSliders(proyecto)
        If _opciones.Tapado = LayeringOptions.LoTapado.Mascara Then
            For Each r In Resultados.Values
                ' Lo que se ve en el preview, con los retoques del pincel. Se suma a lo que el usuario ya tenia marcado.
                FormaDe(proyecto, r.Target).MaskedVertices.UnionWith(FormaDe(Trabajo, r.Target).MaskedVertices)
            Next
        End If
        proyecto.LayeringPapeles = _papeles.ToDictionary(Function(x) x.Key,
            Function(x) New Papel With {.Capa = x.Value.Capa, .Cambia = x.Value.Cambia, .Tapa = x.Value.Tapa, .Oculta = x.Value.Oculta AndAlso (WM_RenderExtensions.GateMutantOn("layering-hide-sticks") OrElse Not _ocultasPorElEditor.Contains(x.Key))},
            StringComparer.OrdinalIgnoreCase)
    End Sub

    ''' <summary>Escribe pesos en una forma y guarda los que tenia. Devuelve los vertices que no se pudieron escribir.</summary>
    Private Shared Function EscribePesos(proyecto As SliderSet_Class, target As String, nuevos As Dictionary(Of Integer, List(Of (Hueso As String, Peso As Single)))) As List(Of Integer)
        Dim s = FormaDe(proyecto, target)
        If s?.IR_Geometry Is Nothing Then Throw New InvalidOperationException($"Shape '{target}' is not in the project any more.")
        Dim antes = PesosDe(s), omitidos = PhysicsWeightCollapseHelper.ReescribirPesos(s, nuevos)
        If antes.VertexCount > 0 Then proyecto.LayeringPesosOriginales(target) = New PesosCopiados With {.Antes = antes, .Escritos = PesosDe(s)}
        Return omitidos
    End Function

    ''' <summary>Los pesos que tiene ahora esa forma, en una copia que no cambia con ella.</summary>
    Private Shared Function PesosDe(s As Shape_class) As ShapeSkinningData
        Dim r = s.IR_Geometry.GetSkinning()
        If r.VertexCount = 0 Then Return r
        r.BoneIndices = DirectCast(r.BoneIndices.Clone(), Byte())
        r.BoneWeights = DirectCast(r.BoneWeights.Clone(), System.Half())
        Return r
    End Function

    ''' <summary>Saca lo que esta herramienta puso antes en esas formas: sus datos de los sliders y los pesos copiados. Devuelve las formas cuyos pesos cambio otro
    ''' despues (el usuario, otra herramienta): esos quedan.</summary>
    Private Shared Function VolverAlOriginal(proyecto As SliderSet_Class, targets As ICollection(Of String)) As List(Of String)
        Dim ajenos As New List(Of String)
        For Each n In Nombres
            ReescribeSlider(proyecto, n, targets, New Dictionary(Of String, List(Of OSD_DataDiff_Class)))
        Next
        For Each kv In proyecto.LayeringPesosOriginales.Where(Function(x) targets.Contains(x.Key, StringComparer.OrdinalIgnoreCase)).ToList()
            proyecto.LayeringPesosOriginales.Remove(kv.Key)
            Dim s = FormaDe(proyecto, kv.Key)
            ' Una forma quitada, o recortada desde entonces (split, zap aplicado): sus pesos de antes ya no son de esta malla.
            If s?.IR_Geometry Is Nothing OrElse s.IR_Geometry.VertexCount <> kv.Value.Antes.VertexCount Then Continue For
            Dim ahora = s.IR_Geometry.GetSkinning(), escritos = kv.Value.Escritos
            If ahora.WeightsPerVertex = escritos.WeightsPerVertex AndAlso ahora.BoneIndices.AsSpan().SequenceEqual(escritos.BoneIndices) AndAlso ahora.BoneWeights.AsSpan().SequenceEqual(escritos.BoneWeights) Then
                PhysicsWeightCollapseHelper.RestaurarPesos(s, kv.Value.Antes)
            Else
                ajenos.Add(kv.Key)
            End If
        Next
        Refresca(proyecto)
        Return ajenos
    End Function

    ''' <summary>Escribe los sliders con lo que cada forma del resultado tiene de cada uno.</summary>
    Private Sub EscribeSliders(proyecto As SliderSet_Class)
        Dim chico = WM_Config.SliderSize.Small, formas = Resultados.Values.ToDictionary(Function(r) r.Target, Function(r) r, StringComparer.OrdinalIgnoreCase)
        Dim fix = Function(suyo As Func(Of WM_Config.SliderSize, Boolean)) formas.ToDictionary(Function(x) x.Key,
            Function(x) x.Value.Deltas.Where(Function(d) suyo(d.Key)).SelectMany(Function(d) d.Value).OrderBy(Function(kv) kv.Key).
                Select(Function(kv) New OSD_DataDiff_Class With {.Index = kv.Key, .X = kv.Value.X, .Y = kv.Value.Y, .Z = kv.Value.Z}).ToList(), StringComparer.OrdinalIgnoreCase)
        If proyecto.GenWeights Then
            ReescribeSlider(proyecto, NombreFix, formas.Keys, fix(Function(t) t <> chico), grande:=100.0F, chico:=0.0F)
            ReescribeSlider(proyecto, NombreFixChico, formas.Keys, fix(Function(t) t = chico), grande:=0.0F, chico:=100.0F)
        Else
            ReescribeSlider(proyecto, NombreFix, formas.Keys, fix(Function(t) True), grande:=100.0F, chico:=100.0F)
        End If
        If _opciones.Tapado = LayeringOptions.LoTapado.SliderZap Then
            ' El desplazamiento de un zap no se aplica: solo marca el vertice, y tiene que ser distinto de cero (el (0,1,0) del editor).
            ReescribeSlider(proyecto, NombreZap, formas.Keys, formas.ToDictionary(Function(x) x.Key,
                Function(x) x.Value.Zap.OrderBy(Function(v) v).Select(Function(v) New OSD_DataDiff_Class With {.Index = v, .X = 0, .Y = 1, .Z = 0}).ToList(), StringComparer.OrdinalIgnoreCase),
                grande:=100.0F, chico:=100.0F)
        End If
        Refresca(proyecto)
    End Sub

    ''' <summary>Rehace el slider: lo que tenia, menos las formas <paramref name="quitar"/>, mas <paramref name="datos"/>. Sin datos, no queda slider.</summary>
    Private Shared Sub ReescribeSlider(proyecto As SliderSet_Class, nombre As String, quitar As ICollection(Of String), datos As Dictionary(Of String, List(Of OSD_DataDiff_Class)),
                                       Optional grande As Single = 100.0F, Optional chico As Single = 100.0F)
        Dim todos As New List(Of KeyValuePair(Of String, List(Of OSD_DataDiff_Class)))
        Dim previo = proyecto.SliderConNombre(nombre)
        If previo IsNot Nothing Then
            ' Lo que queda es de las formas que no se rehacen: con el valor que tenia.
            If datos.Count = 0 Then
                grande = previo.Default_Setting(WM_Config.SliderSize.Big)
                chico = previo.Default_Setting(WM_Config.SliderSize.Small)
            End If
            For Each d In previo.Datas
                If quitar.Contains(d.Target, StringComparer.OrdinalIgnoreCase) Then Continue For
                todos.Add(New KeyValuePair(Of String, List(Of OSD_DataDiff_Class))(d.Target, d.RelatedOSDBlocks.SelectMany(Function(b) b.SnapshotDiffs()).ToList()))
            Next
            proyecto.QuitarSlider(previo)
        End If
        todos.AddRange(datos)
        todos.RemoveAll(Function(x) x.Value.Count = 0)
        If todos.Count = 0 Then Return
        Dim slid As New Slider_class(nombre, proyecto, TriMorphType.Position)
        If nombre = NombreZap Then slid.IsZap = True Else slid.IsManoloFix = True
        ' Con GenWeights el .osp guarda uno por peso (big / small) y sin el, uno solo.
        slid.Default_Setting(WM_Config.SliderSize.Big) = grande
        slid.Default_Setting(WM_Config.SliderSize.Small) = chico
        proyecto.Sliders.Add(slid)
        For Each x In todos
            Dim nombreDato = proyecto.Check_Unique_DataName(x.Key.Replace(":", "_"), nombre)
#If DEBUG Then
            ' WmMismaEscenaGate --layering [data-name]'s mutant: the name put together by hand, as the package had it.
            If WM_RenderExtensions.GateMutantOn("layering-data-name-by-hand") Then nombreDato = x.Key.Replace(":", "_") & nombre
#End If
            slid.Datas.Add(New Slider_Data_class(nombreDato, slid, x.Key, proyecto.LocalOsdFileName))
            Dim bloque As New OSD_Block_Class(proyecto.OSDContent_Local) With {.BlockName = nombreDato, .DataDiff = x.Value}
            bloque.RebuildCompactArrays()
            proyecto.OSDContent_Local.Blocks.Add(bloque)
        Next
    End Sub

    Private Shared Sub Refresca(proyecto As SliderSet_Class)
        For Each s In proyecto.Shapes
            s.MorphDiffs = Nothing
        Next
        proyecto.NotifySlidersChanged()
        proyecto.InvalidateAllLookupCaches()
    End Sub

End Class
