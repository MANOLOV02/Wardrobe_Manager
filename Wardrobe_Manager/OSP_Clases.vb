' Version Uploaded of Wardrobe 3.2.0
Imports System.DirectoryServices.ActiveDirectory
Imports System.Globalization
Imports System.IO
Imports System.Net.Http.Json
Imports System.Numerics
Imports System.Text.Json
Imports System.Text.Json.Serialization
Imports System.Text.RegularExpressions
Imports System.Xml
Imports MaterialLib
Imports NiflySharp
Imports NiflySharp.Blocks
Imports NiflySharp.Structs
Imports FO4_Base_Library
Imports Wardrobe_Manager.Wardrobe_Manager_Form


Public Class SlidersPreset_Class
    Public Property Name As String = ""
    Public Property SetName As String = ""
    Public Property GroupNames As New List(Of String)
    Public Property Filename As String = ""
    Public Property Sliders As New List(Of PresetSlider_Class)
End Class


Public Class PresetSlider_Class
    Public Property Name As String = ""
    Public Property DisplayName As String = ""
    Public Property Size As WM_Config.SliderSize = WM_Config.SliderSize.Default
    Public Property Value As Single = 0
    Public Property Category As String = "(Unknown)"
End Class

' ---------------------------------------------------------------------------
' Ejemplo mínimo de carga
' ---------------------------------------------------------------------------
Public Class SliderPresetCollection

    Public Property Presets As New SortedDictionary(Of String, SlidersPreset_Class)
    Public Property Categories As New Dictionary(Of String, List(Of String()))
    Public Property Poses As New Dictionary(Of String, Poses_class)

    Public Sub LoadPosesBS(PosesPath As String)
        If IO.Directory.Exists(PosesPath) = False Then Exit Sub
        Dim filesPoses = FilesDictionary_class.EnumerateFilesWithSymlinkSupport(PosesPath, "*.xml", False).ToList
        For Each xmlpath In filesPoses
            If IO.File.Exists(xmlpath) = False Then Continue For
            Try
                Dim rawXml As String = IO.File.ReadAllText(xmlpath)
                ' Cargar el documento desde el string corregido
                Dim doc As XDocument = XDocument.Parse(rawXml)
                For Each pose As XElement In doc.Root.Elements("Pose")
                    Dim pos As New Poses_class With {
                .Source = Poses_class.Pose_Source_Enum.BodySlide,
                .Name = pose.Attribute("name").Value.ToString,
                .Version = 1,
                .Skeleton = "CBBE",
                .Transforms = New Dictionary(Of String, PoseTransformData)
            }
                    If Not IsNothing(pose.Attribute("WMPose")) Then
                        If pose.Attribute("WMPose").Value = "true" Then
                            pos.Source = Poses_class.Pose_Source_Enum.WardrobeManager
                        End If
                    End If
                    For Each Bonepose As XElement In pose.Elements("Bone")
                        Dim Tr As New PoseTransformData
                        If Not IsNothing(Bonepose.Attribute("scale")) Then
                            Tr.Scale = Single.Parse(Bonepose.Attribute("scale").Value, CultureInfo.InvariantCulture)
                        End If
                        Tr.Yaw = Single.Parse(Bonepose.Attribute("rotX").Value, CultureInfo.InvariantCulture)
                        Tr.Pitch = Single.Parse(Bonepose.Attribute("rotY").Value, CultureInfo.InvariantCulture)
                        Tr.Roll = Single.Parse(Bonepose.Attribute("rotZ").Value, CultureInfo.InvariantCulture)
                        Tr.X = Single.Parse(Bonepose.Attribute("transX").Value, CultureInfo.InvariantCulture)
                        Tr.Y = Single.Parse(Bonepose.Attribute("transY").Value, CultureInfo.InvariantCulture)
                        Tr.Z = Single.Parse(Bonepose.Attribute("transZ").Value, CultureInfo.InvariantCulture)
                        Tr.LeerPerEje(Bonepose)
                        Dim bon = Bonepose.Attribute("name").Value.ToString
                        pos.Transforms.Add(bon, Tr)
                    Next
                    pos.Filename = xmlpath
                    ' Last-wins on duplicate keys: two poses (across files) can resolve to the same
                    ' key; .Add would throw a duplicate-key exception that the catch below would
                    ' mis-report as a file read error. Indexer assignment keeps the latest.
                    Poses(pos.ToString) = pos
                Next
            Catch ex As Exception
                Logger.LogLazy(Function() $"[POSES] Error reading pose file '{xmlpath}': {ex}")
                MsgBox("Error reading pose file " + xmlpath, vbCritical, "Error")
            End Try
        Next
    End Sub
    Public Sub LoadDefaultPose()
        Dim pos As New Poses_class With {
            .Source = Poses_class.Pose_Source_Enum.None,
            .Name = "None",
            .Version = 1,
            .Skeleton = "CBBE",
            .Transforms = New Dictionary(Of String, PoseTransformData)
        }
        Poses.Add(pos.ToString, pos)
    End Sub
    Public Sub LoadPosesSAM(PosesPath As String)
        If IO.Directory.Exists(PosesPath) = False Then Exit Sub
        Dim filesPoses = FilesDictionary_class.EnumerateFilesWithSymlinkSupport(PosesPath, "*.json", False).ToList
        Dim opts As New JsonSerializerOptions With {.PropertyNameCaseInsensitive = True, .NumberHandling = JsonNumberHandling.AllowReadingFromString}
        For Each xmlpath In filesPoses
            If IO.File.Exists(xmlpath) = False Then Continue For
            Try
                Dim json As String = IO.File.ReadAllText(xmlpath)
                Dim model As Poses_class = JsonSerializer.Deserialize(Of Poses_class)(json, opts)
                ' Deserialize can return Nothing for an empty/whitespace JSON file (the literal
                ' "null", or a document that produces no object) — guard before dereferencing so
                ' an empty file is diagnosed as such, not as a read failure.
                If model Is Nothing Then
                    Logger.LogLazy(Function() $"[POSES] SAM pose file produced no pose (empty/null JSON): '{xmlpath}'.")
                    Continue For
                End If
                model.Filename = xmlpath
                ' Last-wins on duplicate keys (see LoadPoses): indexer assignment avoids a
                ' duplicate-key exception that would be mis-reported as a read error.
                Poses(model.ToString) = model
            Catch ex As Exception
                Logger.LogLazy(Function() $"[POSES] Error reading pose file '{xmlpath}': {ex}")
                MsgBox("Error reading pose file " + xmlpath, vbCritical, "Error")
            End Try
        Next
    End Sub
    Public Sub LoadCategories(xmlFolder As String)
        ' Carga el documento XML
        Categories.Clear()
        If IO.Directory.Exists(xmlFolder) = False Then Exit Sub
        Dim files = FilesDictionary_class.EnumerateFilesWithSymlinkSupport(xmlFolder, "*.xml", False).ToList
        For Each xmlPath In files
            Try
                Dim rawXml As String = IO.File.ReadAllText(xmlPath)
                ' Arreglar posibles errores de formato: insertar espacio antes de 'displayname'
                rawXml = rawXml.Replace("""displayname", """ displayname")

                ' Cargar el documento desde el string corregido
                Dim doc As XDocument = XDocument.Parse(rawXml)

                ' Recorre cada elemento <Category>
                For Each categoryElem As XElement In doc.Root.Elements("Category")
                    Dim categoryName As String = CStr(categoryElem.Attribute("name").Value)
                    Dim sliderNames As New List(Of String())()
                    If Categories.TryGetValue(categoryName, sliderNames) = False Then
                        sliderNames = New List(Of String())()
                        Categories.Add(categoryName, sliderNames)
                    Else
                        sliderNames = Categories(categoryName)
                    End If

                    ' Agrega cada atributo "name" de <Slider>
                    For Each sliderElem As XElement In categoryElem.Elements("Slider")
                        Dim valname As String = CStr(sliderElem.Attribute("name").Value)
                        Dim valdisplay As String = CStr(sliderElem.Attribute("displayname").Value)
                        Dim sliderName As String() = {valname, valdisplay}
                        Dim match = sliderNames.FirstOrDefault(Function(pf) valname.Equals(pf(0), StringComparison.OrdinalIgnoreCase))
                        If match IsNot Nothing Then
                            match(1) = valdisplay
                        Else
                            sliderNames.Add(sliderName)
                        End If

                    Next

                Next
            Catch ex As Exception
                MsgBox("Error reading Category file " + xmlPath, vbCritical, "Error")
            End Try
        Next

    End Sub

    ''' <summary>Carga los presets de un .xml.
    ''' <para><paramref name="silencioso"/> existe para el modo consola: el Catch de abajo abria un
    ''' MsgBox, y en un `--build` headless ese cartel BLOQUEA para siempre porque no hay nadie que lo
    ''' cierre. El resto del camino headless si esta cuidado —BuildingForm gatea sus dos dialogos con
    ''' `Not Headless` y el CLI carga los .osp en modo CollectIssues, que nunca abre carteles—: este
    ''' lector era el unico que se habia quedado afuera de ese diseno.</para></summary>
    Public Sub LoadFromXml(path As String, Optional silencioso As Boolean = False)
        Try
            Dim doc = XDocument.Load(path)
            For Each xp In doc.Root.Elements("Preset")
                Dim nameAttr = xp.Attribute("name")?.Value
                Dim setAttr = xp.Attribute("set")?.Value
                If String.IsNullOrEmpty(nameAttr) Then
                    Throw New InvalidDataException($"<Preset> missing required 'name' in '{path}'")
                End If
                If String.IsNullOrEmpty(setAttr) Then
                    Throw New InvalidDataException($"<Preset name=""{nameAttr}""> missing required 'set' in '{path}'")
                End If

                Dim groups = xp.Elements("Group").Select(Function(g) g.Attribute("name")?.Value).Where(Function(n) Not String.IsNullOrEmpty(n)).ToList()


                Dim p As New SlidersPreset_Class With {
                    .Name = nameAttr,
                    .SetName = setAttr,
                    .GroupNames = groups,
                    .Filename = path
                }

                For Each ss In xp.Elements("SetSlider")
                    Dim sliderName = ss.Attribute("name")?.Value
                    ' ⭐ El filtro de `size` va ANTES de validar `value`: el canonico descarta la entrada
                    ' por size primero (SliderPresets.cpp) y ni mira el resto. Al reves, una
                    ' entrada que el canonico saltea entera pero con `value` corrupto tiraba
                    ' InvalidDataException y el Catch de mas abajo se llevaba TODOS los presets del
                    ' archivo, donde BodySlide solo se saltea esa linea.
                    Dim sizeRaw = ss.Attribute("size")?.Value?.ToLowerInvariant()
                    If sizeRaw <> "small" AndAlso sizeRaw <> "big" AndAlso
                       sizeRaw <> "default" AndAlso sizeRaw <> "both" Then Continue For
                    Dim sz As WM_Config.SliderSize = If(sizeRaw = "small", WM_Config.SliderSize.Small,
                                             If(sizeRaw = "big", WM_Config.SliderSize.Big,
                                                                  WM_Config.SliderSize.Default))

                    Dim valText = ss.Attribute("value")?.Value
                    If String.IsNullOrEmpty(sliderName) Then
                        Throw New InvalidDataException($"<SetSlider> missing 'name' in preset '{nameAttr}' of '{path}'")
                    End If
                    Dim valueFloat As Single
                    If Not Single.TryParse(valText, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, valueFloat) Then
                        Throw New InvalidDataException($"<SetSlider name=""{sliderName}""> has invalid or missing 'value' in preset '{nameAttr}' of '{path}'")
                    End If

                    p.Sliders.Add(New PresetSlider_Class With {
                        .Name = sliderName,
                        .Size = sz,
                        .Value = valueFloat
                         })
                Next
                ' ⛔ EL DUPLICADO SE DESCARTA, NO SE RENOMBRA. SYNC: `SliderPresets.cpp:213-216`
                '     if (presetFileNames.find(presetName) != presetFileNames.end()) {
                '         element = element->NextSiblingElement("Preset"); continue; }
                ' o sea: gana el PRIMER archivo que lo trae y el resto se saltea.
                '
                ' Acá se renombraba a "<nombre>_1" y se quedaban los dos. Eso fabricaba un preset
                ' FANTASMA: el combo mostraba "CustomPreset_1" pero ese nombre NO EXISTE en ningún XML,
                ' así que "Delete" lo buscaba en el archivo, no lo encontraba y **no borraba nada** — el
                ' preset volvía en el siguiente arranque y no había forma de sacarlo desde la app.
                ' Caso real medido en FO4: `CustomPreset` está en `BigBewbz.xml` y en
                ' `dianka's body_outfit.xml`.
                '
                ' El log NO es un cambio de comportamiento (el canónico saltea en silencio): es lo mínimo
                ' para que un preset que no aparece en la lista tenga una explicación en algún lado.
                If Presets.ContainsKey(p.Name) Then
                    Dim nombreDup = p.Name, archivoDup = path
                    Logger.LogLazy(Function() $"[PRESETS] '{nombreDup}' de '{archivoDup}' se DESCARTA: ya lo trajo otro archivo (ley de SliderPresets.cpp:213-216).")
                    Continue For
                End If
                Presets.Add(p.Name, p)
            Next
        Catch ex As Exception
            If silencioso Then
                Console.Error.WriteLine("Error reading Preset file " & path & ": " & ex.Message)
            Else
                MsgBox("Error reading Preset file " + path, vbCritical, "Error")
            End If
        End Try

    End Sub
    Public Shared Function Clone(Sl As SlidersPreset_Class, Filename As String, nombre As String) As SlidersPreset_Class
        Dim nuevo As New SlidersPreset_Class With {.Name = nombre, .Filename = Filename, .GroupNames = Sl.GroupNames.ToList, .SetName = Sl.SetName}
        For Each sli In Sl.Sliders
            Dim cop As New PresetSlider_Class With {.Name = sli.Name, .Size = sli.Size, .Value = sli.Value}
            nuevo.Sliders.Add(cop)
        Next
        Return nuevo
    End Function

End Class
Public Class OSD_Class
    ''' <summary>nifly EPSILON. Ver el clamp por componente en Load().</summary>
    Public Const OsdDiffEpsilon As Single = 0.0001F

    Public Property Header As Byte() = {0, 68, 83, 79}
    Public Property Version As Byte() = {1, 0, 0, 0}
    Public Property Datablocks As Integer = 0
    Public Property Blocks As New List(Of OSD_Block_Class)
    Public Property ParentSlider As SliderSet_Class

    Sub New(Parent As SliderSet_Class)
        ParentSlider = Parent
    End Sub
    Public Shared ReadOnly FileLocks As New Dictionary(Of String, Object)()
    Public Shared ReadOnly FileLocksSync As New Object

    Public Sub Load(FilenameParameter As String())
        Blocks.Clear()
        For Each Filename In FilenameParameter
            If Not IO.File.Exists(Filename) Then Continue For

            Dim fileBytes As Byte() = Nothing

            ' Path single-slider: lock por archivo + lectura directa a bytes.
            ' NO toca el FileBytesCache: fuera de bulk el cache queda vacio.
            Dim fileLock As Object
                SyncLock FileLocksSync
                    Dim value As Object = Nothing
                    If Not FileLocks.TryGetValue(Filename, value) Then
                        value = New Object()
                        FileLocks(Filename) = value
                    End If
                    fileLock = value
                End SyncLock
                SyncLock fileLock
                    fileBytes = IO.File.ReadAllBytes(Filename)
                End SyncLock

            ' Parse from memory — zero contention, multiple workers pueden parsear
            ' sus copias independientes sobre el mismo array de bytes (read-only).
            Using stream As New IO.MemoryStream(fileBytes, writable:=False)
                Using reader As New IO.BinaryReader(stream)
                    Header = reader.ReadBytes(4)
                    Version = reader.ReadBytes(4)
                    Datablocks = CInt(reader.ReadUInt32 And &H7FFFFFFFL)
                    For x = 0 To Datablocks - 1
                        Dim Namelenght As Byte = reader.ReadByte
                        Dim namebytes As Byte() = reader.ReadBytes(Namelenght)
                        Dim block As New OSD_Block_Class(Me) With {
                            .BlockName = (System.Text.Encoding.UTF8.GetString(namebytes)),
                            .SourceOsdFile = IO.Path.GetFileName(Filename)}
                        Dim DifDatas = CType(reader.ReadUInt16, Int32)
                        ' O5.1: Pre-allocate compact arrays + DataDiff list in one pass
                        block.IndicesCompact = New Integer(DifDatas - 1) {}
                        block.DeltasCompact = New Single(DifDatas * 3 - 1) {}
                        block.DataDiff = New List(Of OSD_DataDiff_Class)(DifDatas)
                        For y As Int32 = 0 To DifDatas - 1
                            Dim idx = reader.ReadUInt16()
                            ' Clamp por componente igual que BodySlide, que lo hace al PARSEAR el .osd
                            ' (DiffData.cpp -> nifly Vector3::clampEpsilon, EPSILON = 1e-4f), no al
                            ' emitir. Por eso su geometria de build tambien esta clampeada, no solo el .tri.
                            ' Este es el UNICO lector de OSD del repo y llena aca DataDiff + los dos
                            ' arrays compactos, asi que no pueden desincronizarse.
                            Dim vx = reader.ReadSingle() : If Math.Abs(vx) < OsdDiffEpsilon Then vx = 0.0F
                            Dim vy = reader.ReadSingle() : If Math.Abs(vy) < OsdDiffEpsilon Then vy = 0.0F
                            Dim vz = reader.ReadSingle() : If Math.Abs(vz) < OsdDiffEpsilon Then vz = 0.0F
                            block.IndicesCompact(y) = idx
                            block.DeltasCompact(y * 3) = vx
                            block.DeltasCompact(y * 3 + 1) = vy
                            block.DeltasCompact(y * 3 + 2) = vz
                            block.DataDiff.Add(New OSD_DataDiff_Class With {.Index = idx, .X = vx, .Y = vy, .Z = vz})
                        Next
                        Blocks.Add(block)
                    Next
                End Using
            End Using
        Next
        If Not IsNothing(ParentSlider) Then ParentSlider.InvalidateShapeDataLookupCache()
    End Sub

    Public Sub Clone_block(source As OSD_Block_Class)
        Dim nuewblock = New OSD_Block_Class(Me) With {.BlockName = source.BlockName}
        For Each dat In source.DataDiff
            nuewblock.DataDiff.Add(New OSD_DataDiff_Class() With {.Index = dat.Index, .X = dat.X, .Y = dat.Y, .Z = dat.Z})
        Next
        ' O5.1: Clone compact arrays if available
        If source.IndicesCompact IsNot Nothing Then
            nuewblock.IndicesCompact = CType(source.IndicesCompact.Clone(), Integer())
            nuewblock.DeltasCompact = CType(source.DeltasCompact.Clone(), Single())
        Else
            nuewblock.RebuildCompactArrays()
        End If
        Me.Blocks.Add(nuewblock)
        If Not IsNothing(ParentSlider) Then ParentSlider.InvalidateShapeDataLookupCache()

    End Sub

    ''' <summary>
    ''' Fusiona los bloques homonimos en uno solo sumando los diffs por indice — la misma semantica
    ''' que aplica el motor de morphs de WM (LoadMorphTargets + ApplyMorph_CPU acumulan todos los
    ''' RelatedOSDBlocks). Deja el archivo legible por BodySlide, que ante nombres repetidos se queda
    ''' con el primero y tira el resto.
    '''
    ''' Sin duplicados devuelve la MISMA lista: el caso normal no cambia un solo byte.
    ''' Case-insensitive porque asi los busca WM (GetLocalOsdBlocksByNameCached).
    ''' </summary>
    Friend Shared Function MergeBlocksByName(source As List(Of OSD_Block_Class)) As List(Of OSD_Block_Class)
        If source Is Nothing OrElse source.Count < 2 Then Return source

        Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim hasDupes As Boolean = False
        For Each b In source
            If b Is Nothing Then Continue For
            If Not seen.Add(If(b.BlockName, "")) Then
                hasDupes = True
                Exit For
            End If
        Next
        If Not hasDupes Then Return source

        ' Los bloques fusionados son COPIAS: mutar los originales haria que grabar dos veces acumulara
        ' dos veces. Los que no tienen homonimo se devuelven por referencia (no se tocan).
        Dim merged As New List(Of OSD_Block_Class)(source.Count)
        Dim byName As New Dictionary(Of String, OSD_Block_Class)(StringComparer.OrdinalIgnoreCase)
        Dim slotOf As New Dictionary(Of OSD_Block_Class, Dictionary(Of Integer, Integer))(ReferenceEqualityComparer.Instance)

        For Each b In source
            If b Is Nothing Then Continue For
            Dim name = If(b.BlockName, "")
            Dim target As OSD_Block_Class = Nothing

            If Not byName.TryGetValue(name, target) Then
                ' Copia defensiva: se materializa recien cuando llega un homonimo (abajo), asi que
                ' aca se guarda el original y se recuerda su posicion en `merged`.
                byName(name) = b
                merged.Add(b)
                Continue For
            End If

            ' Segundo (o siguiente) bloque con este nombre: a partir de aca hace falta un acumulador
            ' propio. Se clona una sola vez y se reemplaza en `merged`.
            Dim slots As Dictionary(Of Integer, Integer) = Nothing
            If Not slotOf.TryGetValue(target, slots) Then
                Dim copy As New OSD_Block_Class(target.ParentOSDContent) With {.BlockName = target.BlockName}
                For Each d In target.DataDiff
                    copy.DataDiff.Add(New OSD_DataDiff_Class With {.Index = d.Index, .X = d.X, .Y = d.Y, .Z = d.Z})
                Next
                slots = New Dictionary(Of Integer, Integer)(copy.DataDiff.Count)
                For k = 0 To copy.DataDiff.Count - 1
                    slots(CInt(copy.DataDiff(k).Index)) = k
                Next
                merged(merged.IndexOf(target)) = copy
                byName(name) = copy
                slotOf(copy) = slots
                target = copy
            End If

            For Each d In b.DataDiff
                Dim idx As Integer = CInt(d.Index)
                Dim pos As Integer
                If slots.TryGetValue(idx, pos) Then
                    Dim cur = target.DataDiff(pos)
                    cur.X += d.X : cur.Y += d.Y : cur.Z += d.Z
                Else
                    slots(idx) = target.DataDiff.Count
                    target.DataDiff.Add(New OSD_DataDiff_Class With {.Index = d.Index, .X = d.X, .Y = d.Y, .Z = d.Z})
                End If
            Next
            target.RebuildCompactArrays()
        Next

        Return merged
    End Function

    ''' <summary>
    ''' Escribe el <c>.osd</c>. Devuelve True SÓLO si el archivo se escribió de verdad.
    '''
    ''' ⛔ Era un <c>Sub</c> con DOS salidas silenciosas sin escribir (el usuario dice "No" al
    ''' reemplazar, y <c>Header</c> en Nothing). Quien re-apunta los <c>&lt;Data&gt;</c> del .osp a este
    ''' archivo (Save_Shapedatas) NO puede hacerlo si el archivo no se escribió: dejaría el .osp
    ''' apuntando a algo que no existe.
    '''
    ''' ⚠️ El False NO cubre todo: los Throw de más abajo (nombre &gt; 255 bytes, &gt; 65535 diffs) no
    ''' retornan, PROPAGAN, y por eso el llamador no debe re-apuntar nada. Esa mitad sigue vigente.
    '''
    ''' ⛔ LO QUE ESTE PÁRRAFO DECÍA Y YA NO ES CIERTO: decía que esos Throw salen «DESPUÉS de que
    ''' FileMode.Create ya truncó el archivo destino» y que «el .osd queda destruido en disco». Acá
    ''' abajo ya no hay ningún <c>FileMode.Create</c>: se escribe por
    ''' <c>EscrituraEnElLugar.GuardarConCopia</c>, que primero deja una copia VERIFICADA del contenido
    ''' anterior y, si el cuerpo tira después de haber empezado, RESTAURA el destino desde esa copia y
    ''' vuelve a tirar. Y si no pudo dejar la copia, no llega a tocar el destino: el archivo queda
    ''' intacto. O sea que el .osd NO queda destruido en ninguno de los dos casos.
    ''' <para>La ley entera —incluido el único resto: si la restauración automática también falla, el
    ''' contenido anterior queda en el <c>.npcm.prev</c> que nombra el mensaje del error— vive en el
    ''' docstring de <c>GuardarConCopia</c>, que es su casa. No se repite acá para que no vuelva a
    ''' pasar esto: una copia de la ley que se quedó vieja y contradecía al código tres líneas
    ''' más abajo.</para>
    ''' </summary>
    Public Function Save_As(Filename As String, Overwrite As Boolean,
                            Optional lote As BSA_BA2_Library_DLL.EscrituraEnElLugar.LoteConCopias = Nothing) As Boolean
        If IO.File.Exists(Filename) AndAlso Overwrite = False Then
            If MsgBox("ODS File already exists, replace?", vbYesNo, "Warning") = MsgBoxResult.No Then
                Return False
            End If
        End If

        If IsNothing(Me.Header) Then Return False
        ' Se escribe ENCIMA del .osd que ya está, con copia previa. Los Throw que menciona el comentario
        ' de arriba (nombre > 255 bytes, > 65535 diffs) salían DESPUÉS de truncar y dejaban el .osd
        ' destruido en disco: ahora `GuardarConCopia` restaura solo el contenido anterior.
        BSA_BA2_Library_DLL.EscrituraEnElLugar.GuardarConCopia(Filename,
         Sub(stream)
            ' ⛔ `leaveOpen:=True` NO ES OPCIONAL: el cuerpo NO es dueño del stream. Sin esto, el
            ' `End Using` del BinaryWriter CIERRA el FileStream que abrió `EscribirNucleo`, y el
            ' `fs.Flush(True)` que corre después del cuerpo revienta con ObjectDisposedException
            ' ("Cannot access a closed file") y se lleva la app puesta. Crash real en producción:
            ' «Copy to pack» → Procesa_Singles → Save_Shapedatas → acá.
            ' La codificación es la MISMA que usa el constructor de un parámetro
            ' (`UTF8Encoding(False, True)`), así que los bytes no se mueven — y en este cuerpo ni
            ' siquiera se usa: `Header` y `Version` son `Byte()` y los nombres van por
            ' `Write(nameBytes)`, o sea todas las sobrecargas son `Write(Byte())`, nunca
            ' `Write(String)`. Se pasa explícita igual, para que el cambio sea neutro por
            ' construcción y no por inspección.
            Using Writer As New IO.BinaryWriter(stream, New System.Text.UTF8Encoding(False, True), leaveOpen:=True)

                ' BodySlide indexa los bloques del .osd con `outDataDiffs.emplace(dataName, ...)` sobre
                ' un unordered_map (DiffData.cpp): emplace NO sobreescribe, asi que ante nombres
                ' repetidos se queda con el PRIMERO y descarta el resto. WM en cambio los SUMA
                ' (LoadMorphTargets apila todos los RelatedOSDBlocks y ApplyMorph_CPU acumula), y
                ' MaterializeEditableLocalBlocks los crea homonimos a proposito. Sin fusionar, un .osd
                ' escrito por WM no es round-trippable por BodySlide/OutfitStudio: pierde diffs.
                Dim blocksToWrite = MergeBlocksByName(Blocks)
                Writer.Write(Header)
                Writer.Write(Version)
                Writer.Write(CType(blocksToWrite.Count, UInt32))
                For x = 0 To blocksToWrite.Count - 1
                    Dim blk = blocksToWrite(x)
                    ' Largo en BYTES, no en chars: BSOS escribe dataName.length() (bytes UTF-8) y el
                    ' lector hace resize(nameLength) + read(nameLength). Con un nombre no-ASCII,
                    ' BlockName.Length (chars) < bytes UTF-8 y el archivo salia corrupto.
                    Dim nameBytes = System.Text.Encoding.UTF8.GetBytes(If(blk.BlockName, ""))
                    If nameBytes.Length > Byte.MaxValue Then
                        Throw New InvalidOperationException($"OSD block name '{blk.BlockName}' encodes to {nameBytes.Length} bytes, exceeds the 255-byte format limit")
                    End If
                    Writer.Write(CByte(nameBytes.Length))
                    Writer.Write(nameBytes)
                    Dim DifDatas = blk.DataDiff.Count
                    ' The OSD format stores the diff count in a 16-bit field. A larger count would
                    ' wrap silently here while the loop below still writes every entry, producing a
                    ' corrupt file. Detect and fail loudly instead.
                    If DifDatas > UInt16.MaxValue Then
                        Throw New InvalidOperationException($"OSD block '{blk.BlockName}' has {DifDatas} diffs, exceeds UInt16 max")
                    End If
                    Writer.Write(CType(DifDatas, UInt16))
                    ' O5.1: Use compact arrays when available for faster sequential write
                    If blk.IndicesCompact IsNot Nothing AndAlso blk.IndicesCompact.Length = DifDatas Then
                        For y = 0 To DifDatas - 1
                            Writer.Write(CType(blk.IndicesCompact(y), UInt16))
                            Writer.Write(blk.DeltasCompact(y * 3))
                            Writer.Write(blk.DeltasCompact(y * 3 + 1))
                            Writer.Write(blk.DeltasCompact(y * 3 + 2))
                        Next
                    Else
                        For y = 0 To DifDatas - 1
                            Writer.Write(CType(blk.DataDiff(y).Index, UInt16))
                            Writer.Write(CType(blk.DataDiff(y).X, Single))
                            Writer.Write(CType(blk.DataDiff(y).Y, Single))
                            Writer.Write(CType(blk.DataDiff(y).Z, Single))
                        Next
                    End If
                Next
                Writer.Flush()
            End Using
         End Sub,
         lote)
        Return True
    End Function

    ''' <summary>
    ''' Primer <c>BlockName</c> que aparece en MÁS DE UN archivo <c>.osd</c> distinto, o
    ''' <c>Nothing</c> si no hay ninguno. Sólo participan los bloques con
    ''' <see cref="OSD_Block_Class.SourceOsdFile"/> no vacío — los creados en memoria no salieron de
    ''' ningún archivo.
    '''
    ''' ⛔ Es el gate de los .osd locales MÚLTIPLES. Un mismo nombre en dos archivos NO es
    ''' representable una vez que Save_Shapedatas colapsa todo a un solo archivo:
    '''   · <see cref="MergeBlocksByName"/> los SUMARÍA en uno solo, y
    '''   · BodySlide, que indexa con <c>emplace</c> (DiffData.cpp), se queda con el PRIMERO y
    '''     descarta el resto.
    ''' O sea que uno de los dos morphs se pierde por cualquiera de los dos caminos. Por eso se
    ''' rechaza al CARGAR y no al guardar: así el estado inconsistente nunca llega a existir en
    ''' memoria, y el error sale por el canal de ReportLoadIssue en vez de como excepción desde el
    ''' botón Guardar (que además dejaría a medias a Agrega_Proyecto / Merge_Proyecto / el editor).
    '''
    ''' ⚠️⛔ El corpus NO puede exhibir esto: de los 3.716 .osd instalados ninguno tiene nombres
    ''' repetidos adentro, y el único sliderSet con 2 .osd locales (COR - CBBE Body Special) comparte
    ''' CERO nombres entre sus dos archivos. Por §9 de las reglas epistémicas el gate de esta rama
    ''' TIENE que ser un self-test sintético — y ese self-test TODAVÍA NO EXISTE: esta función no
    ''' tiene hoy ningún llamador fuera de Load_and_Check_Shapedata, así que la rama con choque
    ''' nunca se ejercita. No dar por verificada esta función hasta escribirlo.
    ''' </summary>
    Friend Shared Function FindCrossFileBlockNameClash(source As List(Of OSD_Block_Class)) As String
        If source Is Nothing OrElse source.Count < 2 Then Return Nothing

        Dim primerArchivo As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        For Each b In source
            If b Is Nothing OrElse String.IsNullOrWhiteSpace(b.BlockName) Then Continue For
            If String.IsNullOrEmpty(b.SourceOsdFile) Then Continue For

            Dim visto As String = Nothing
            If Not primerArchivo.TryGetValue(b.BlockName, visto) Then
                primerArchivo(b.BlockName) = b.SourceOsdFile
            ElseIf Not String.Equals(visto, b.SourceOsdFile, StringComparison.OrdinalIgnoreCase) Then
                Return b.BlockName
            End If
        Next

        Return Nothing
    End Function
End Class
Public Class OSD_Block_Class
    Public Property BlockName As String
    Public Property DataDiff As New List(Of OSD_DataDiff_Class)
    Public Property ParentOSDContent As OSD_Class

    ''' <summary>
    ''' Nombre del <c>.osd</c> del que salió este bloque (sin carpeta), o <c>Nothing</c> si se creó en
    ''' memoria. Hace falta porque <see cref="OSD_Class.Blocks"/> es UNA sola lista con TODOS los .osd
    ''' externos del sliderSet fusionados, y el nombre de bloque NO es único entre archivos: sin esto
    ''' un <c>&lt;Data&gt;</c> se lleva también el bloque homónimo del otro .osd.
    ''' </summary>
    Public Property SourceOsdFile As String

    ' --- O5.1: Compact array storage for cache-friendly access ---
    ' Populated during binary Load; avoids per-element object traversal in hot paths.
    ' IndicesCompact(i) corresponds to DeltasCompact(i*3), DeltasCompact(i*3+1), DeltasCompact(i*3+2)
    Public IndicesCompact() As Integer
    Public DeltasCompact() As Single ' interleaved [x0,y0,z0, x1,y1,z1, ...]

    Sub New(Parent As OSD_Class)
        Me.ParentOSDContent = Parent
    End Sub

    ''' <summary>
    ''' Rebuilds compact arrays from the current DataDiff list.
    ''' Call after modifying DataDiff externally (editor, conform, merge, etc.).
    ''' </summary>
    Public Sub RebuildCompactArrays()
        Dim n = DataDiff.Count
        If n = 0 Then
            IndicesCompact = Array.Empty(Of Integer)()
            DeltasCompact = Array.Empty(Of Single)()
            Exit Sub
        End If

        IndicesCompact = New Integer(n - 1) {}
        DeltasCompact = New Single(n * 3 - 1) {}
        For i = 0 To n - 1
            Dim d = DataDiff(i)
            IndicesCompact(i) = d.Index
            DeltasCompact(i * 3) = d.X
            DeltasCompact(i * 3 + 1) = d.Y
            DeltasCompact(i * 3 + 2) = d.Z
        Next
    End Sub

    ''' <summary>Deep copy of DataDiff list (snapshot before mutation).</summary>
    Public Function SnapshotDiffs() As List(Of OSD_DataDiff_Class)
        Return DataDiff.Select(Function(d) New OSD_DataDiff_Class() With {.Index = d.Index, .X = d.X, .Y = d.Y, .Z = d.Z}).ToList()
    End Function

End Class
Public Class OSD_DataDiff_Class
    Public Property Index As Integer
    Public Property X As Single
    Public Property Y As Single
    Public Property Z As Single

End Class
Public Class Clone_Materials_class
    Private Shared ReadOnly allowedExtensions As String() = New String() {".bgsm", ".bgem"}
    Private Class ClonePlan
        Public ReadOnly MaterialJobs As New Dictionary(Of String, MaterialJob)(StringComparer.OrdinalIgnoreCase)
        Public ReadOnly TextureJobs As New Dictionary(Of String, TextureJob)(StringComparer.OrdinalIgnoreCase)
        Public ReadOnly Bindings As New List(Of ShapeMaterialBinding)
        ''' <summary>Ranuras de textura que viven DENTRO del NIF (shapes sin archivo de material).</summary>
        Public ReadOnly InlineSlots As New List(Of InlineTextureSlot)
        ''' <summary>Índices de BSShaderTextureSet ya enumerados: varias shapes pueden COMPARTIR el bloque.</summary>
        Public ReadOnly SeenInlineTexsets As New HashSet(Of Integer)
        ''' <summary>Ola 7h round 4g (user decision): the materials CommitMaterialJobs wrote as they were read - partial or with the
        ''' engine's defaults - each with MaterialFileReader.AvisoAlGuardar's warning.</summary>
        Public ReadOnly AvisosDeMaterial As New List(Of (Fuente As String, Aviso As String))
    End Class

    Private Class ShapeMaterialBinding
        Public Property Shader As INiShader
        Public Property MaterialSourceKey As String = ""
        Public Property FallbackShaderMaterialName As String = ""
    End Class

    ''' <summary>Una ranura de textura que vive DENTRO del NIF (shader sin archivo de material).
    ''' <paramref name="Original"/> son los bytes tal cual están; <paramref name="Write"/> los reemplaza en
    ''' el bloque. NO hay MaterialJob asociado: el material ficticio no existe y no se inventa.</summary>
    Private Class InlineTextureSlot
        Public Property Original As String = ""
        Public Property SourceKey As String = ""
        Public Property Write As Action(Of String)
    End Class

    Private Class MaterialJob
        Public Property Source As String = ""
        Public Property Extension As String = ""
        Public Property RelativeSourceDirectory As String = ""
        Public Property TargetReference As String = ""
        Public Property TargetFullPath As String = ""
        Public Property Required As Boolean = False

        Public Property Scanned As Boolean = False
        Public Property Resolving As Boolean = False
        Public Property Resolved As Boolean = False
        Public Property Succeeded As Boolean = False
        Public Property NeedsWrite As Boolean = False
        Public Property OverwriteApproved As Boolean = False
        ''' <summary>La clave está en el diccionario pero el archivo no tiene bytes. Ver ScanMaterialJob.</summary>
        Public Property Unreadable As Boolean = False

        Public Property FinalReference As String = ""

        Public Property BaseTexturePropertyName As String = ""
        Public Property RootMaterialSource As String = ""
        Public Property RootMaterialResolved As String = ""

        Public ReadOnly TextureReferences As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Public ReadOnly ResolvedTextureReferences As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    End Class

    Private Class TextureJob
        Public Property SourceKey As String = ""
        Public Property OriginalRelative As String = ""
        Public Property TargetRelative As String = ""
        Public Property TargetFullPath As String = ""

        Public Property Resolved As Boolean = False
        Public Property Succeeded As Boolean = False
        Public Property NeedsWrite As Boolean = False
        Public Property OverwriteApproved As Boolean = False
        Public Property FinalRelative As String = ""
    End Class
    Private Shared Function BuildTextureDictionaryKey(filename As String) As String
        If String.IsNullOrWhiteSpace(filename) Then Return ""

        Dim normalized = NormalizeTextureReference(filename)
        Return (TexturesPrefix & normalized).Correct_Path_Separator
    End Function

    Private Shared Function PrefetchDictionaryFiles(paths As IEnumerable(Of String)) As Dictionary(Of String, Byte())
        Dim result As New Dictionary(Of String, Byte())(StringComparer.OrdinalIgnoreCase)
        If IsNothing(paths) Then Return result

        Dim normalized = paths.
    Where(Function(p) String.IsNullOrWhiteSpace(p) = False).
    Select(Function(p) p.Correct_Path_Separator).
    Distinct(StringComparer.OrdinalIgnoreCase).
    Where(Function(p)
              Dim location As FilesDictionary_class.File_Location = Nothing
              Return FilesDictionary_class.Dictionary.TryGetValue(p, location) AndAlso
                     Not IsNothing(location) AndAlso
                     location.IsLosseFile = False
          End Function).
    ToArray()

        If normalized.Length = 0 Then Return result

        Dim loaded = FilesDictionary_class.GetMultipleFilesBytes(normalized)

        For i As Integer = 0 To normalized.Length - 1
            result(normalized(i)) = loaded(i)
        Next

        Return result
    End Function

    ''' <summary>Huella del DOM del <c>.osp</c> que contiene a este proyecto. Es lo que determina los
    ''' bytes que escribiría <c>Save_Pack_As</c> (<c>xml.Save(fs)</c>), así que dos huellas iguales
    ''' implican dos guardados byte-idénticos.
    ''' <para>⛔ NO SE USA <c>GetProjectFileSignature</c>: ésa mide el ARCHIVO EN DISCO (fecha y tamaño),
    ''' no el documento en memoria — respondería "sin cambios" justo cuando el DOM se movió y el archivo
    ''' todavía no, que es el caso que hay que detectar.</para>
    ''' <para>Devuelve "" si no hay DOM que medir; el llamador trata eso como "no sé", o sea guarda.</para></summary>
    Private Shared Function HuellaDelDom(project As SliderSet_Class) As String
        Try
            Dim doc = project?.ParentOSP?.xml
            If doc Is Nothing OrElse doc.DocumentElement Is Nothing Then Return ""
            Dim bytes = System.Text.Encoding.UTF8.GetBytes(doc.OuterXml)
            Return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))
        Catch
            ' No se pudo medir ⇒ "no sé" ⇒ el llamador guarda. El lado seguro del error es escribir.
            Return ""
        End Try
    End Function

    ''' <param name="elLlamadorGuardaElPack">El llamador AFIRMA que el <c>.osp</c> ya quedó escrito en
    ''' disco con el DOM actual (es lo que hacen <c>Agrega_Proyecto</c> y <c>Merge_Proyecto</c> con su
    ''' <c>Save_Pack_As</c> antes de volver). Con True se saltea el <c>Save_Pack</c> del final.
    ''' <para>⛔ SÓLO SE PASA True DONDE ESTÁ PROBADO. En <c>Procesa_Singles</c> y <c>Merge_Singles</c>
    ''' la prueba es el retorno: <c>Agrega_Proyecto</c> tiene UN solo camino de éxito y su última
    ''' sentencia antes del <c>Return</c> es el <c>Save_Pack_As</c>, así que un resultado no-Nothing
    ''' implica pack guardado. En <c>MergeIntoTargetButton_Click</c> NO se pasa: ahí el guardado depende
    ''' de que al menos un <c>Merge_Proyecto</c> haya tenido éxito y <c>Merge_Part</c> no lo reporta —
    ''' afirmarlo sin prueba dejaría el .osp repartido contra un .osd ya colapsado, que es exactamente
    ''' el daño que el <c>Save_Pack</c> de abajo existe para evitar.</para>
    ''' <para>⛔ Y AUN ASÍ NO SE LE CREE: el salteo exige ADEMÁS que <see cref="HuellaDelDom"/> pruebe
    ''' que el DOM no se movió mientras corría este método. La afirmación del llamador sola no alcanza
    ''' para no escribir el proyecto del usuario.</para>
    ''' <para>MEDIDO, y por eso el parámetro existe: en un lote de 50 ítems este <c>Save_Pack</c> es la
    ''' SEGUNDA copia completa del <c>.osp</c> por ítem (<c>GuardarConCopia</c> copia el destino antes de
    ''' pisarlo), y el pack CRECE con cada ítem agregado — o sea que el término crece con el cuadrado del
    ''' lote. Es el único de los seis <c>GuardarConCopia</c> por ítem que no es red legítima: reescribe
    ''' un archivo que esta misma corrida acaba de escribir, con los mismos bytes.</para></param>
    Public Shared Sub Clone_Materials_For_Project(project As SliderSet_Class, overwrite As Boolean, Optional context As ProjectLoadContext = Nothing,
                                                  Optional elLlamadorGuardaElPack As Boolean = False)
        Dim loadContext = If(context, ProjectLoadContext.CreateInteractive())
        Dim plan As New ClonePlan
        If OSP_Project_Class.Load_and_Check_Shapedata(project, loadContext) = False Then Exit Sub
        ' ⛔ HUELLA DEL DOM AL ENTRAR. Es lo que hace SEGURO saltear el Save_Pack del final cuando el
        ' llamador ya guardó: `Save_Pack_As` escribe `xml.Save(fs)`, o sea que los bytes del .osp son
        ' una función PURA del DOM — si el DOM no cambió, el guardado sería byte por byte el mismo
        ' archivo que ya está en disco. No se le cree al llamador y listo: se MIDE.
        Dim domAlEntrar As String = HuellaDelDom(project)
        CollectClonePlan(project, plan)

        For Each job In plan.MaterialJobs.Values.ToList()
            ResolveMaterialJob(plan, job, overwrite)
        Next

        ' ⭐ Las texturas inline NO cuelgan de ningún MaterialJob, así que el bucle de arriba no las toca:
        ' se resuelven acá, y ANTES de PromoteNewerSkippedFiles, que es quien lee los .NeedsWrite ya
        ' calculados. ResolveTextureJob es idempotente (guard `If job.Resolved Then Exit Sub`), así que un
        ' SourceKey compartido entre una ranura inline y una textura de material no se re-resuelve ni diverge.
        For Each slot In plan.InlineSlots
            Dim inlineTextureJob As TextureJob = Nothing
            If plan.TextureJobs.TryGetValue(slot.SourceKey, inlineTextureJob) Then
                ResolveTextureJob(inlineTextureJob, overwrite)
            End If
        Next

        If Not overwrite Then
            PromoteNewerSkippedFiles(plan)
        End If

        CommitTextureJobs(plan, overwrite)
        CommitMaterialJobs(plan, overwrite)
        If plan.AvisosDeMaterial.Count > 0 Then OSP_Project_Class.ReportLoadIssue(loadContext, BuildMaterialSavedWithEngineDefaultsIssue(project, plan.AvisosDeMaterial))
        ApplyShapeBindings(plan)
        ApplyInlineTextureBindings(plan)

        project.InvalidateAllLookupCaches()
        ' ⛔ SI NO SE ESCRIBIO LA SHAPEDATA, NO SE TOCA EL .osp. `RepointLocalDatasTo` vive DENTRO del
        ' `If osdEscrito Then`, y las dos salidas False de `Save_Shapedatas` estan ANTES: con False el DOM
        ' NO quedo colapsado, asi que el `Save_Pack` de abajo no tiene nada que sincronizar. (Es `Exit Sub`
        ' y no `Return False` porque esto es un Sub, no una Function.)
        ' ⛔⛔ EL LOTE NACE ACA, Y NO ANTES. Todo lo de arriba (`CollectClonePlan`, `CommitMaterialJobs`,
        ' `ApplyShapeBindings`) o no toca el disco o escribe la salida REGENERABLE de `ManoloCloned\` por
        ' `EscrituraEnElLugar.Escribir` — que por ley no lleva copia y se rehace sola en la corrida
        ' siguiente. Meterla al lote seria cambiarle la clase al artefacto y poner una copia por material.
        '
        ' Lo que SI es una unidad son las cinco etapas de abajo: los cuatro archivos que escribe
        ' `Save_Shapedatas` y el `.osp` del `Save_Pack`. Sin lote, un fallo en la etapa del `.nif` dejaba el
        ' `.osd` COLAPSADO en disco contra un `.osp` todavia REPARTIDO, y con eso
        ' `FindCrossFileBlockNameClash` rechaza el proyecto al cargar: deja de abrir.
        ' ⛔ Y ESTA PUERTA NO LA CUBRIA EL CABLEADO DE Agrega_Proyecto NI EL DEL EDITOR: el boton de
        ' REPARAR entra por acá sin pasar por ninguno de los dos, y en los otros dos call sites este metodo
        ' corre DESPUES de que aquel lote ya se confirmo. Medido en `Tools\LoteProyectoGate` (caso R).
        Dim lote = BSA_BA2_Library_DLL.EscrituraEnElLugar.NuevoLote()
        Try
            If Not project.Save_Shapedatas(True, lote) Then
                Logger.LogLazy(Function() "[WM] Clone_Materials_For_Project: no se pudo guardar la shapedata reparada; no se toca el .osp")
                ' ⛔⛔ ACA NO SE CONFIRMA — Y NO ES POR LAS DUDAS. Hoy este False implica CERO archivos
                ' escritos, y esta RASTREADO, no supuesto: `Save_Shapedatas` tiene dos `Return False` (la
                ' pregunta de overwrite, que no escribe nada, y `Not osdEscrito`), y `OSD_Class.Save_As`
                ' tiene sus dos `Return False` ANTES de su `GuardarConCopia` — entre la escritura y su
                ' `Return True` no hay ninguno; sus dos `Throw` salen como EXCEPCION, no como False. Y nada
                ' muta el disco antes de esa primera llamada.
                ' Pero eso es una propiedad FRAGIL: alcanza con que alguien agregue una validacion
                ' post-escritura que devuelva False en vez de tirar, o una quinta etapa con esa forma, para
                ' que confirmar acá pase a commitear un conjunto PARCIAL — el defecto exacto que este lote
                ' existe para impedir— y nada se pondria rojo. Dejando caer al `Finally`, el resultado es
                ' correcto en los dos mundos: hoy el lote no tiene ninguna etapa con copia y deshacer es un
                ' no-op exacto (costo cero); si mañana alguien introduce ese camino, se restaura.
                Exit Sub
            End If

        ' ⛔ Save_Shapedatas COLAPSA los <Data> locales a un solo .osd, y para eso MUTA el XML del .osp.
        ' El camino expuesto es el botón de REPARAR materiales (TryRepairCloneIssue), que va de
        ' Load_and_Check_Shapedata a UnloadShapeData sin tocar el .osp en toda la cadena.
        ' Sin esto, en un proyecto con VARIOS .osd locales el archivo queda colapsado en disco mientras
        ' el .osp sigue repartido ⇒ en el arranque siguiente los mismos bloques aparecen en los DOS
        ' archivos y FindCrossFileBlockNameClash lo rechaza: el proyecto pasa de andar a no cargar.
        '
        ' ⛔ Y CUANDO EL LLAMADOR YA LO GUARDÓ, NO SE VUELVE A ESCRIBIR. Este comentario ya decía que en
        ' tres de los cuatro llamadores "el colapso queda en no-op" porque venían de Agrega_Proyecto /
        ' Merge_Proyecto — pero el Save_Pack se hacía IGUAL, y no es gratis: GuardarConCopia copia el
        ' .osp entero antes de pisarlo, así que era una segunda copia completa del pack POR ÍTEM, sobre
        ' un pack que crece con cada ítem del lote. Ahora el llamador que puede PROBAR que ya guardó lo
        ' dice (ver el param), y los que no, no.
        ' El guard de File.Exists cubre el ParentOSP dummy (sin archivo), cuyo Filename da "Unknown".
            Dim pack = project.ParentOSP
            ' Unidad COMPLETA: no hay `.osp` que mantener consistente con la shapedata recien escrita.
            If pack Is Nothing OrElse Not IO.File.Exists(pack.Filename) Then
                lote.Confirmar()
                Exit Sub
            End If

        ' ⛔ SE SALTEA SÓLO SI ESTÁ PROBADO, y la prueba es una implicación cerrada, no un juicio: el
        ' llamador afirma que ya escribió el .osp con el DOM de ese momento, y la huella dice que el DOM
        ' NO CAMBIÓ desde que entramos. Como `Save_Pack_As` serializa el DOM y nada más, escribir ahora
        ' produciría exactamente los mismos bytes que ya están en disco.
        ' Si el DOM SÍ cambió, se guarda igual aunque el llamador haya dicho que guardó — un .osp
        ' repartido contra un .osd ya colapsado es el daño que este Save_Pack existe para evitar, y no
        ' se lo cambia por una afirmación.
            ' Unidad COMPLETA: la huella PRUEBA que el `.osp` en disco es byte-identico al que se
            ' escribiria, asi que saltearlo equivale a haberlo escrito.
            If elLlamadorGuardaElPack AndAlso domAlEntrar <> "" AndAlso domAlEntrar = HuellaDelDom(project) Then
                lote.Confirmar()
                Exit Sub
            End If

            pack.Save_Pack(True, lote)
            ' Recien acá las cinco etapas estan en disco: el proyecto es consistente.
            lote.Confirmar()
        Finally
            ' Si no se confirmo, deshace en orden inverso y NUNCA tira (taparia la excepcion real).
            lote.Dispose()
        End Try
    End Sub

    Private Shared Sub CollectClonePlan(project As SliderSet_Class, plan As ClonePlan)
        Dim nif = project.NIFContent
        For Each shap In project.Shapes
            If IsNothing(shap.RelatedNifShader) Then Continue For

            Dim shad = shap.RelatedNifShader

            ' ⛔ LA GUARDA VA ACÁ, que es donde el agujero existe. GetShaderMaterialName TIRA para
            ' cualquier shader que no sea BSLightingShaderProperty/BSEffectShaderProperty, y desde este
            ' llamador nadie lo atrapa: un shader exótico volteaba el clone ENTERO del proyecto. Se
            ' saltea la shape y se DICE — saltear en silencio sería peor que tirar. (El detector
            ' GetShapesMissingCloneMaterial ya tenía su propio Try.)
            Dim originalMaterialName As String
            Try
                originalMaterialName = GetShaderMaterialName(shad)
            Catch
                Logger.LogLazy(Function() $"[WM] CollectClonePlan: shader no soportado en shape '{shap.Nombre}' ({shad.GetType.Name}); se saltea del clone")
                Continue For
            End Try

            ' ⭐ SIN ARCHIVO DE MATERIAL ⇒ SÓLO TEXTURAS. No se fabrica un .bgsm/.bgem que no existe: las
            ' referencias viven en el NIF y se reapuntan ahí mismo. Es el caso normal en SSE. Antes esta
            ' shape caía en el camino de material con clave "" y no se clonaba NADA.
            If IsInlineMaterialBinding(originalMaterialName) Then
                For Each slot In EnumerateInlineTextureSlots(nif, shad, plan.SeenInlineTexsets)
                    Dim inlineJob = GetOrCreateTextureJob(plan, ResolveTextureCloneRepairReference(slot.Original))
                    If IsNothing(inlineJob) Then Continue For
                    slot.SourceKey = inlineJob.SourceKey
                    plan.InlineSlots.Add(slot)
                Next
                Continue For
            End If

            Dim materialSourceKey As String = ResolveCloneRepairSourceKey(originalMaterialName)

            plan.Bindings.Add(New ShapeMaterialBinding With {
                .Shader = shad,
                .MaterialSourceKey = materialSourceKey,
                .FallbackShaderMaterialName = NormalizeMaterialReference(originalMaterialName)
            })

            If materialSourceKey <> "" Then
                RegisterMaterialDirectory(plan, materialSourceKey)
            End If
        Next
    End Sub

    ''' <summary>¿Esta shape va por el camino de SÓLO TEXTURAS?
    '''
    ''' UN SOLO EJE: ¿existe un archivo de material? Se responde con el diccionario, no con la forma del
    ''' nombre — un Name que no es un path ("Skin", un nombre de bloque de SSE) y uno que apunta a un
    ''' .bgsm borrado dan el MISMO resultado y merecen la misma rama.
    '''
    '''  a. Sin nombre ⇒ inline. Es EXACTAMENTE el predicado del lector canónico
    '''     (Nifcontent_Class_Manolo.GetRelatedMaterial: `fullpath = ""` ⇒ Create_From_Shader).
    '''  b. Con nombre pero SIN entrada en el diccionario ⇒ inline de facto. "Ya tiene material" significa
    '''     que el material EXISTE; si no está, las únicas texturas reales de esa shape son las del NIF.
    '''     Sin esta ley, en SSE una shape con Name a un .bgsm ausente no se clona NI se reporta.
    '''
    ''' ⛔ NO HAY TERCERA LEY PARA EL CLON ROTO SIN ORIGINAL, y la tentación es fuerte porque parece que
    ''' mandarlo a inline lo sacaría del reporte CloneMaterialSourceMissing. NO lo saca:
    ''' BuildCloneMaterialMissingOriginalIssue decide con IsBrokenCloneMissingOriginal directo, sin
    ''' consultar este predicado. Lo único que haría esa ley es mandar la shape al camino de material sin
    ''' job, o sea a que ApplyShapeBindings le reescriba el Name. Y sería redundante:
    ''' IsBrokenCloneMissingOriginal = True exige `directKey ∉ diccionario`, que ES la ley b.
    '''
    ''' ⚠️ ContainsKey y NO "se puede leer": este predicado corre por shape en CADA carga con Deep Analize
    ''' y leer bytes acá costaría descomprimir BA2. La defensa contra la entrada rancia vive en el sitio de
    ''' LECTURA (ver el guard de ScanMaterialJob), no acá.</summary>
    Private Shared Function IsInlineMaterialBinding(materialName As String) As Boolean
        If NormalizeMaterialReference(materialName) = "" Then Return True
        Dim key As String = ResolveCloneRepairSourceKey(materialName)
        If key = "" Then Return True
        Return FilesDictionary_class.Dictionary.ContainsKey(key) = False
    End Function

    ''' <summary>Ranuras de textura de un shader SIN archivo de material.
    ''' ⛔ DEDUPE POR BLOQUE: varias shapes pueden COMPARTIR el mismo BSShaderTextureSet — es intencional
    ''' en el motor y hay código nuestro que lo explota (FaceGenBuilder). `seenTexsets` es del PLAN. Los
    ''' consumidores de DIAGNÓSTICO pasan Nothing: son por shape, y compartir estado ahí haría que la
    ''' segunda shape de un texset compartido saliera "sin nada pendiente".</summary>
    Private Shared Function EnumerateInlineTextureSlots(nif As Nifcontent_Class_Manolo,
                                                        shad As INiShader,
                                                        seenTexsets As HashSet(Of Integer)) As List(Of InlineTextureSlot)
        Dim slots As New List(Of InlineTextureSlot)
        If IsNothing(nif) OrElse IsNothing(shad) Then Return slots

        Dim bslsp = TryCast(shad, BSLightingShaderProperty)
        If bslsp IsNot Nothing Then
            If IsNothing(bslsp.TextureSetRef) OrElse bslsp.TextureSetRef.Index = -1 Then Return slots
            If seenTexsets IsNot Nothing AndAlso seenTexsets.Add(bslsp.TextureSetRef.Index) = False Then Return slots
            Dim texset = TryCast(nif.Blocks(bslsp.TextureSetRef.Index), BSShaderTextureSet)
            If IsNothing(texset) OrElse IsNothing(texset.Textures) Then Return slots
            ' ⛔ SÓLO las ranuras QUE YA EXISTEN. El conteo es POR JUEGO (SSE 9, FO4 10) y Sync recalcula
            ' _numTextures desde .Count: rellenar a 8 como hace EnsureShaderTextureSetSlots movería bytes
            ' que nadie pidió. Recorrer .Count es agnóstico al juego.
            For i As Integer = 0 To texset.Textures.Count - 1
                AddInlineTexsetSlot(slots, texset, i)
            Next
            Return slots
        End If

        Dim bsesp = TryCast(shad, BSEffectShaderProperty)
        If bsesp Is Nothing Then Return slots
        ' Los ocho NiString4 del effect shader — el MISMO juego que lee/escribe
        ' FO4UnifiedMaterial_Class.Create_From_Shader / Save_To_Shader. No hay bloque compartido que
        ' dedupear: viven dentro del propio shader.
        AddInlineStringSlot(slots, bsesp.SourceTexture)
        AddInlineStringSlot(slots, bsesp.NormalTexture)
        AddInlineStringSlot(slots, bsesp.GreyscaleTexture)
        AddInlineStringSlot(slots, bsesp.EnvMapTexture)
        AddInlineStringSlot(slots, bsesp.EnvMaskTexture)
        AddInlineStringSlot(slots, bsesp.LightingTexture)
        AddInlineStringSlot(slots, bsesp.ReflectanceTexture)
        AddInlineStringSlot(slots, bsesp.EmitGradientTexture)
        Return slots
    End Function

    ''' <summary>⛔ El lambda captura el PARÁMETRO, no la variable del For: en VB la vida de un local
    ''' declarado dentro de un bucle no es por iteración. Pasar (texset, index) como argumentos hace el
    ''' capture por invocación. NiString4 es CLASE y Textures es List(Of NiString4), así que mutar
    ''' .Content toca el bloque real del NIF.</summary>
    Private Shared Sub AddInlineTexsetSlot(slots As List(Of InlineTextureSlot),
                                           texset As BSShaderTextureSet, index As Integer)
        Dim entry = texset.Textures(index)
        If IsNothing(entry) OrElse String.IsNullOrWhiteSpace(entry.Content) Then Exit Sub
        slots.Add(New InlineTextureSlot With {
            .Original = entry.Content,
            .Write = Sub(v) texset.Textures(index).Content = v
        })
    End Sub

    Private Shared Sub AddInlineStringSlot(slots As List(Of InlineTextureSlot), target As NiString4)
        If IsNothing(target) OrElse String.IsNullOrWhiteSpace(target.Content) Then Exit Sub
        slots.Add(New InlineTextureSlot With {
            .Original = target.Content,
            .Write = Sub(v) target.Content = v
        })
    End Sub

    ''' <summary>Qué archivo hay que LEER para materializar esta referencia. Normalmente la referencia
    ''' misma; pero si dice "ManoloCloned\x" y ese archivo NO está, el original "x" queda ADENTRO del
    ''' propio nombre del clon y se reconstruye sin más información. Análogo exacto de
    ''' TryResolveBrokenCloneOriginalSourceKey para materiales.
    '''
    ''' ⛔ StartsWith(CLONED_PREFIX) y NO el Contains de dos tokens de BuildClonedTextureRelativePath:
    ''' sólo se puede desarmar el prefijo que pusimos NOSOTROS, y sólo al principio.
    ''' Caso "ManoloCloned\ManoloMods\foo\x.dds" con el clon ausente y "ManoloMods\foo\x.dds" presente:
    ''' entra acá, devuelve el original, y como BuildClonedTextureRelativePath es no-op sobre un path que
    ''' contiene "ManoloMods", el job queda Target == Original ⇒ NO se re-clona archivo y
    ''' ApplyInlineTextureBindings SÍ reapunta la ranura al archivo real que existe. Ésa es la reparación
    ''' correcta, y converge en una pasada.</summary>
    Private Shared Function ResolveTextureCloneRepairReference(textureName As String) As String
        Dim normalized As String = NormalizeTextureReference(textureName)
        If normalized = "" Then Return ""
        If FilesDictionary_class.Dictionary.ContainsKey(BuildTextureDictionaryKey(normalized)) Then Return normalized

        If Not normalized.StartsWith(WM_PackUnpack.CLONED_PREFIX, StringComparison.OrdinalIgnoreCase) Then Return normalized
        Dim original As String = normalized.Substring(WM_PackUnpack.CLONED_PREFIX.Length)
        If original = "" Then Return normalized
        If FilesDictionary_class.Dictionary.ContainsKey(BuildTextureDictionaryKey(original)) Then Return original
        Return normalized
    End Function

    ''' <summary>Reapunta las ranuras del NIF a la textura clonada.
    ''' ⛔ LA CONDICIÓN SE COMPARA CONTRA LA RANURA, NO CONTRA EL JOB. Comparar contra job.OriginalRelative
    ''' rompe dos casos:
    '''   · job no clonable (BA2 no habilitado, original ausente) ⇒ FinalRelative vuelve a OriginalRelative,
    '''     que está en minúsculas y sin prefijo: escribirlo movería bytes sin haber clonado nada;
    '''   · clon ROTO reparado ⇒ el job sale del ORIGINAL, así que FinalRelative ≠ OriginalRelative y
    '''     parecería un cambio, pero la ranura YA decía ManoloCloned\… : el archivo se re-clona y el NIF
    '''     no se toca.</summary>
    Private Shared Sub ApplyInlineTextureBindings(plan As ClonePlan)
        For Each slot In plan.InlineSlots
            Dim job As TextureJob = Nothing
            If plan.TextureJobs.TryGetValue(slot.SourceKey, job) = False Then Continue For
            If IsNothing(job) OrElse Not job.Succeeded Then Continue For

            If NormalizeTextureReference(slot.Original).Equals(job.FinalRelative, StringComparison.OrdinalIgnoreCase) Then Continue For

            Dim final As String = job.FinalRelative
            If HasTexturesAnchor(slot.Original) Then final = TexturesPrefix & final
            ' ⛔ .Invoke EXPLÍCITO. En VB la invocación implícita de un delegado vale para VARIABLES y
            ' CAMPOS, no para PROPIEDADES: `slot.Write(x)` se parsea como acceso a propiedad parametrizada
            ' y da BC30057 "Demasiados argumentos", con Option Strict On Y Off.
            slot.Write.Invoke(final.Correct_Path_Separator)
        Next
    End Sub

    ''' <summary>¿La referencia lleva el ancla `Textures\`? Se busca EN CUALQUIER POSICIÓN, igual que
    ''' NormalizeGameRelativePath. ⛔ Una ranura puede venir ABSOLUTA ("C:\Games\Data\Textures\armor\x.dds"
    ''' — Nifcontent_Class_Manolo.EnsureMaterialPrefixForGame documenta que existen): ahí la forma original
    ''' NO se puede conservar, porque lo que vamos a escribir es relativo. Con ancla ⇒ se escribe con
    ''' `Textures\`, que es lo que resuelve el motor; relativa pelada sin ancla ⇒ se escribe pelada.</summary>
    Private Shared Function HasTexturesAnchor(reference As String) As Boolean
        If String.IsNullOrWhiteSpace(reference) Then Return False
        Dim normalized As String = reference.Correct_Path_Separator.TrimStart("\"c)
        If normalized.StartsWith(TexturesPrefix, StringComparison.OrdinalIgnoreCase) Then Return True
        Return normalized.IndexOf("\" & TexturesPrefix, StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    Private Shared Function GetShaderMaterialName(shad As INiShader) As String
        Select Case shad.GetType
            Case GetType(BSLightingShaderProperty)
                Return CType(shad, BSLightingShaderProperty).Name.String.Correct_Path_Separator
            Case GetType(BSEffectShaderProperty)
                Return CType(shad, BSEffectShaderProperty).Name.String.Correct_Path_Separator
            Case Else
#If DEBUG Then
                Debugger.Break()
#End If
                Throw New Exception
        End Select
    End Function

    Private Shared Sub SetShaderMaterialName(shad As INiShader, value As String)
        Select Case shad.GetType
            Case GetType(BSLightingShaderProperty)
                CType(shad, BSLightingShaderProperty).Name.String = value
            Case GetType(BSEffectShaderProperty)
                CType(shad, BSEffectShaderProperty).Name.String = value
            Case Else
#If DEBUG Then
                Debugger.Break()
#End If
                Throw New Exception
        End Select
    End Sub

    Private Shared Function NormalizeRelativeDirectory(relative As String) As String
        Dim normalized = relative.Correct_Path_Separator
        If normalized = "." OrElse normalized = ".\" Then Return ""
        If normalized <> "" AndAlso normalized.EndsWith("\"c) = False Then normalized &= "\"
        Return normalized
    End Function

    Private Shared Function NormalizeMaterialReference(materialName As String) As String
        Dim normalized = FO4UnifiedMaterial_Class.CorrectMaterialPath(materialName)
        Return normalized.StripPrefix(MaterialsPrefix)
    End Function

    Private Shared Function NormalizeMaterialSourceKey(materialName As String) As String
        Dim mate As String = NormalizeMaterialReference(materialName)
        If mate = "" Then Return ""
        Return (MaterialsPrefix & mate).Correct_Path_Separator
    End Function

    Private Shared Function ResolveCloneRepairSourceKey(materialName As String) As String
        Dim directKey As String = NormalizeMaterialSourceKey(materialName)
        If directKey = "" Then Return ""
        If FilesDictionary_class.Dictionary.ContainsKey(directKey) Then Return directKey

        Dim originalSourceKey As String = ""
        If TryResolveBrokenCloneOriginalSourceKey(materialName, originalSourceKey) Then
            Return originalSourceKey
        End If

        Return directKey
    End Function

    Private Shared Function TryResolveBrokenCloneOriginalSourceKey(materialName As String, ByRef originalSourceKey As String) As Boolean
        originalSourceKey = ""

        Dim normalized = NormalizeMaterialReference(materialName)
        If normalized.StartsWith("ManoloCloned\", StringComparison.OrdinalIgnoreCase) = False Then Return False

        originalSourceKey = NormalizeMaterialSourceKey(normalized.Substring("ManoloCloned\".Length))
        If originalSourceKey = "" Then Return False

        Return FilesDictionary_class.Dictionary.ContainsKey(originalSourceKey)
    End Function

    Private Shared Function IsBrokenCloneMissingOriginal(materialName As String, ByRef originalSourceKey As String) As Boolean
        originalSourceKey = ""

        Dim directKey As String = NormalizeMaterialSourceKey(materialName)
        If directKey = "" Then Return False
        If FilesDictionary_class.Dictionary.ContainsKey(directKey) Then Return False

        Dim normalized = NormalizeMaterialReference(materialName)
        If normalized.StartsWith("ManoloCloned\", StringComparison.OrdinalIgnoreCase) = False Then Return False

        originalSourceKey = NormalizeMaterialSourceKey(normalized.Substring("ManoloCloned\".Length))
        If originalSourceKey = "" Then Return True

        Return FilesDictionary_class.Dictionary.ContainsKey(originalSourceKey) = False
    End Function

    Private Shared Function NormalizeTextureReference(textureName As String) As String
        Dim normalized = FO4UnifiedMaterial_Class.CorrectTexturePath(textureName)
        Return normalized.StripPrefix(TexturesPrefix)
    End Function

    Private Shared Function BuildClonedTextureRelativePath(textureName As String) As String
        Dim normalized = NormalizeTextureReference(textureName)
        If normalized = "" Then Return ""

        If normalized.Contains("ManoloCloned", StringComparison.OrdinalIgnoreCase) OrElse
           normalized.Contains("ManoloMods", StringComparison.OrdinalIgnoreCase) Then
            Return normalized
        End If

        Return "ManoloCloned\" & normalized
    End Function

    Private Shared Function GetOrCreateMaterialJob(plan As ClonePlan, source As String, required As Boolean) As MaterialJob
        Dim normalizedSource As String = NormalizeMaterialSourceKey(source)
        If normalizedSource = "" Then Return Nothing

        Dim existing As MaterialJob = Nothing
        If plan.MaterialJobs.TryGetValue(normalizedSource, existing) Then
            If required Then existing.Required = True
            Return existing
        End If

        Dim directory As String = IO.Path.GetDirectoryName(normalizedSource).Correct_Path_Separator
        Dim relativeDir As String = NormalizeRelativeDirectory(IO.Path.GetRelativePath(MaterialsPrefix, directory & "\"))

        Dim job As New MaterialJob With {
            .Source = normalizedSource,
            .Extension = IO.Path.GetExtension(normalizedSource).ToLowerInvariant(),
            .RelativeSourceDirectory = relativeDir,
            .TargetReference = BuildClonedMaterialRelativePath(normalizedSource, relativeDir),
            .Required = required
        }

        job.TargetFullPath = IO.Path.Combine(Directorios.Fallout4data, MaterialsPrefix & job.TargetReference).Correct_Path_Separator
        job.FinalReference = job.Source

        plan.MaterialJobs.Add(normalizedSource, job)
        Return job
    End Function

    Private Shared Function GetOrCreateTextureJob(plan As ClonePlan, textureReference As String) As TextureJob
        Dim sourceKey As String = BuildTextureDictionaryKey(textureReference)
        If sourceKey = "" Then Return Nothing

        Dim existing As TextureJob = Nothing
        If plan.TextureJobs.TryGetValue(sourceKey, existing) Then
            Return existing
        End If

        Dim originalRelative As String = NormalizeTextureReference(textureReference)
        Dim targetRelative As String = BuildClonedTextureRelativePath(textureReference)

        Dim job As New TextureJob With {
            .SourceKey = sourceKey,
            .OriginalRelative = originalRelative,
            .TargetRelative = targetRelative,
            .TargetFullPath = IO.Path.Combine(Config_App.Current.FO4EDataPath, TexturesPrefix & targetRelative).Correct_Path_Separator,
            .FinalRelative = originalRelative
        }

        plan.TextureJobs.Add(sourceKey, job)
        Return job
    End Function

    Private Shared Sub RegisterMaterialDirectory(plan As ClonePlan, originalMaterialSource As String)
        Dim normalizedOriginal As String = NormalizeMaterialSourceKey(originalMaterialSource)
        If normalizedOriginal = "" Then Exit Sub
        If FilesDictionary_class.Dictionary.ContainsKey(normalizedOriginal) = False Then Exit Sub

        Dim originalLocation = FilesDictionary_class.Dictionary(normalizedOriginal)
        If Not originalLocation.IsLosseFile AndAlso Not WM_Config.Allowed_To_Clone(originalLocation.BA2File) Then Exit Sub

        Dim directory As String = IO.Path.GetDirectoryName(normalizedOriginal).Correct_Path_Separator

        For Each fil In FilesDictionary_class.GetFilesInDirectory(directory, allowedExtensions)
            Dim normalizedFil As String = fil.Correct_Path_Separator

            Dim location = FilesDictionary_class.Dictionary(normalizedFil)
            If location.IsLosseFile OrElse WM_Config.Allowed_To_Clone(location.BA2File) Then
                GetOrCreateMaterialJob(plan, normalizedFil, normalizedFil.Equals(normalizedOriginal, StringComparison.OrdinalIgnoreCase))
            End If
        Next
    End Sub

    Private Shared Sub RegisterMaterialTextureReference(plan As ClonePlan, job As MaterialJob, propertyName As String, textureReference As String)
        Dim normalizedReference As String = textureReference.Correct_Path_Separator
        job.TextureReferences(propertyName) = normalizedReference

        If String.IsNullOrWhiteSpace(normalizedReference) = False Then
            GetOrCreateTextureJob(plan, normalizedReference)
        End If
    End Sub

    Private Shared Sub ScanMaterialJob(plan As ClonePlan, job As MaterialJob)
        If job.Scanned Then Exit Sub

        ' ⛔ EL EJE DEL PREDICADO ES "HAY CLAVE"; EL DEL LECTOR ES "HAY BYTES". Una entrada del diccionario
        ' puede apuntar a un suelto que ya no está (borrado con WM abierto, cambio de perfil de MO2): nadie
        ' saca la entrada, y GetBytes devuelve Array.Empty — tanto en la rama de suelto como en la de
        ' archive. Sin esto, Deserialize sobre 0 bytes tira y voltea Clone_Materials_For_Project ENTERO,
        ' y TryRepairCloneIssue lo traga como "threw": el MsgBox de fallo salía en cada carga, sin salida.
        Dim payload As Byte() = FilesDictionary_class.GetBytes(job.Source)
        If IsNothing(payload) OrElse payload.Length = 0 Then
            Logger.LogLazy(Function() $"[WM] ScanMaterialJob: '{job.Source}' está en el diccionario pero no tiene bytes; el material se saltea del clone")
            job.Unreadable = True
            job.Scanned = True
            Exit Sub
        End If

        Select Case job.Extension
            Case ".bgsm"
                ' As the engine reads it: binary or JSON, a blend pair MaterialLib cannot represent kept raw (MaterialFileReader).
                Dim material = DirectCast(MaterialFileReader.Leer(payload, GetType(BGSM)).Material, BGSM)

                job.BaseTexturePropertyName = "DiffuseTexture"

                RegisterMaterialTextureReference(plan, job, "NormalTexture", material.NormalTexture)
                RegisterMaterialTextureReference(plan, job, "SmoothSpecTexture", material.SmoothSpecTexture)
                RegisterMaterialTextureReference(plan, job, "GreyscaleTexture", material.GreyscaleTexture)
                RegisterMaterialTextureReference(plan, job, "EnvmapTexture", material.EnvmapTexture)
                RegisterMaterialTextureReference(plan, job, "FlowTexture", material.FlowTexture)
                RegisterMaterialTextureReference(plan, job, "GlowTexture", material.GlowTexture)
                RegisterMaterialTextureReference(plan, job, "DisplacementTexture", material.DisplacementTexture)
                RegisterMaterialTextureReference(plan, job, "InnerLayerTexture", material.InnerLayerTexture)
                RegisterMaterialTextureReference(plan, job, "LightingTexture", material.LightingTexture)
                RegisterMaterialTextureReference(plan, job, "SpecularTexture", material.SpecularTexture)
                RegisterMaterialTextureReference(plan, job, "WrinklesTexture", material.WrinklesTexture)
                RegisterMaterialTextureReference(plan, job, "DistanceFieldAlphaTexture", material.DistanceFieldAlphaTexture)
                RegisterMaterialTextureReference(plan, job, "DiffuseTexture", material.DiffuseTexture)

                Dim temp = NormalizeMaterialReference(material.RootMaterialPath)

                If temp <> "" Then
                    Dim rootSource As String = (MaterialsPrefix & temp).Correct_Path_Separator

                    Dim rootLocation As FilesDictionary_class.File_Location = Nothing
                    If FilesDictionary_class.Dictionary.TryGetValue(rootSource, rootLocation) Then
                        If rootSource.Equals(job.Source, StringComparison.OrdinalIgnoreCase) = False Then
                            If rootLocation.IsLosseFile OrElse WM_Config.Allowed_To_Clone(rootLocation.BA2File) Then
                                job.RootMaterialSource = rootSource
                                GetOrCreateMaterialJob(plan, rootSource, False)
                            End If
                        End If
                    End If
                End If

            Case ".bgem"
                Dim material = DirectCast(MaterialFileReader.Leer(payload, GetType(BGEM)).Material, BGEM)

                job.BaseTexturePropertyName = "BaseTexture"

                RegisterMaterialTextureReference(plan, job, "NormalTexture", material.NormalTexture)
                RegisterMaterialTextureReference(plan, job, "BaseTexture", material.BaseTexture)
                RegisterMaterialTextureReference(plan, job, "EnvmapMaskTexture", material.EnvmapMaskTexture)
                RegisterMaterialTextureReference(plan, job, "EnvmapTexture", material.EnvmapTexture)
                RegisterMaterialTextureReference(plan, job, "GrayscaleTexture", material.GrayscaleTexture)
                RegisterMaterialTextureReference(plan, job, "LightingTexture", material.LightingTexture)
                RegisterMaterialTextureReference(plan, job, "GlowTexture", material.GlowTexture)
                RegisterMaterialTextureReference(plan, job, "SpecularTexture", material.SpecularTexture)

            Case Else
                Throw New Exception
        End Select

        job.Scanned = True
    End Sub

    Private Shared Function ResolveTextureReference(plan As ClonePlan, textureReference As String, overwrite As Boolean, ByRef succeeded As Boolean) As String
        If String.IsNullOrWhiteSpace(textureReference) Then
            succeeded = True
            Return ""
        End If

        Dim job = GetOrCreateTextureJob(plan, textureReference)
        If IsNothing(job) Then
            succeeded = True
            Return ""
        End If

        ResolveTextureJob(job, overwrite)
        succeeded = job.Succeeded
        Return job.FinalRelative
    End Function

    Private Shared Sub ResolveTextureJob(job As TextureJob, overwrite As Boolean)
        If job.Resolved Then Exit Sub

        job.Resolved = True
        job.Succeeded = False
        job.NeedsWrite = False
        job.FinalRelative = job.OriginalRelative

        If job.SourceKey = "" Then
            job.Succeeded = True
            Exit Sub
        End If

        Dim location As FilesDictionary_class.File_Location = Nothing

        FilesDictionary_class.Dictionary.TryGetValue(job.SourceKey, location)

        If IsNothing(location) Then
            Exit Sub
        End If

        If Not location.IsLosseFile AndAlso Not WM_Config.Allowed_To_Clone(location.BA2File) Then
            Exit Sub
        End If

        If job.TargetRelative.Equals(job.OriginalRelative, StringComparison.OrdinalIgnoreCase) Then
            job.Succeeded = True
            job.NeedsWrite = False
            job.FinalRelative = job.OriginalRelative
            Exit Sub
        End If

        If IO.File.Exists(job.TargetFullPath) AndAlso overwrite = False Then
            ' ⛔ EL CLON EXISTE EN DISCO PERO PUEDE NO ESTAR EN EL DICCIONARIO (árbol ManoloCloned copiado
            ' desde un backup con WM abierto). Sin registrarlo acá, CommitTextureJobs lo filtra por
            ' NeedsWrite=False, nadie lo indexa nunca, y el detector lo marca pendiente EN CADA CARGA,
            ' indefinidamente: "reparar" no cambia nada y el aviso de "still pending" no tiene salida.
            ' TryAddDictionaryEntry usa TryAdd, así que el FileDate fabricado no puede pisar una fecha real,
            ' y un PromoteNewerSkippedFiles posterior que registre de nuevo es un TryAdd fallido tolerado.
            RegisterGeneratedDictionaryFile(TexturesPrefix & job.TargetRelative)
            job.Succeeded = True
            job.NeedsWrite = False
            job.FinalRelative = job.TargetRelative
            Exit Sub
        End If

        job.Succeeded = True
        job.NeedsWrite = True
        job.FinalRelative = job.TargetRelative
    End Sub

    Private Shared Sub ResolveMaterialJob(plan As ClonePlan, job As MaterialJob, overwrite As Boolean)
        If job.Resolved Then Exit Sub

        If job.Resolving Then
            Throw New Exception("Circular RootMaterialPath: " & job.Source)
        End If

        job.Resolving = True
        Try
            If job.Scanned = False Then
                ScanMaterialJob(plan, job)
            End If

            ' El material está en el diccionario pero no tiene bytes (ver el guard de ScanMaterialJob).
            ' Se lo deja como NO exitoso para que CommitMaterialJobs —que filtra por NeedsWrite AndAlso
            ' Succeeded— no lo re-lea y vuelva a tirar. FinalReference queda en la forma normalizada, que
            ' es EL MISMO string que ApplyShapeBindings escribiría por el camino del fallback: para esa
            ' shape el comportamiento es idéntico al de siempre.
            ' `Exit Try` corre el Finally (restaura Resolving) y sigue después del End Try.
            If job.Unreadable Then
                job.Succeeded = False
                job.NeedsWrite = False
                job.FinalReference = NormalizeMaterialReference(job.Source)
                job.Resolved = True
                Exit Try
            End If

            Dim baseSucceeded As Boolean = True

            For Each kv In job.TextureReferences
                Dim textureSucceeded As Boolean
                Dim resolvedReference As String = ResolveTextureReference(plan, kv.Value, overwrite, textureSucceeded)

                job.ResolvedTextureReferences(kv.Key) = resolvedReference

                If kv.Key.Equals(job.BaseTexturePropertyName, StringComparison.OrdinalIgnoreCase) Then
                    baseSucceeded = textureSucceeded
                End If
            Next

            If job.RootMaterialSource <> "" Then
                Dim rootJob = GetOrCreateMaterialJob(plan, job.RootMaterialSource, False)
                ResolveMaterialJob(plan, rootJob, overwrite)
                job.RootMaterialResolved = rootJob.FinalReference
            End If

            Dim sourceReference As String = NormalizeMaterialReference(job.Source)

            If job.Required = False AndAlso baseSucceeded = False Then
                job.Succeeded = False
                job.NeedsWrite = False
                job.FinalReference = sourceReference
            Else
                job.Succeeded = True

                If job.TargetReference.Equals(sourceReference, StringComparison.OrdinalIgnoreCase) Then
                    job.NeedsWrite = False
                    job.FinalReference = sourceReference
                Else
                    job.FinalReference = job.TargetReference

                    If IO.File.Exists(job.TargetFullPath) AndAlso overwrite = False Then
                        job.NeedsWrite = False
                    Else
                        job.NeedsWrite = True
                    End If
                End If
            End If

            job.Resolved = True
        Finally
            job.Resolving = False
        End Try
    End Sub

    Private Shared Function GetSourceFileDate(location As FilesDictionary_class.File_Location) As Date
        Return location.FileDate
    End Function

    Private Shared Sub PromoteNewerSkippedFiles(plan As ClonePlan)
        Dim newerTextureJobs As New List(Of TextureJob)
        Dim newerMaterialJobs As New List(Of MaterialJob)

        For Each job In plan.TextureJobs.Values
            If job.Succeeded AndAlso job.NeedsWrite = False AndAlso
               job.TargetRelative <> job.OriginalRelative AndAlso
               IO.File.Exists(job.TargetFullPath) Then

                Dim location As FilesDictionary_class.File_Location = Nothing
                If FilesDictionary_class.Dictionary.TryGetValue(job.SourceKey, location) = False Then Continue For
                If IsNothing(location) Then Continue For

                Dim sourceDate = GetSourceFileDate(location)
                Dim targetDate = IO.File.GetLastWriteTime(job.TargetFullPath)

                If sourceDate > targetDate Then
                    newerTextureJobs.Add(job)
                End If
            End If
        Next

        For Each job In plan.MaterialJobs.Values
            If job.Succeeded AndAlso job.NeedsWrite = False AndAlso
               job.FinalReference <> "" AndAlso
               Not job.TargetReference.Equals(NormalizeMaterialReference(job.Source), StringComparison.OrdinalIgnoreCase) AndAlso
               IO.File.Exists(job.TargetFullPath) Then

                Dim location As FilesDictionary_class.File_Location = Nothing
                If FilesDictionary_class.Dictionary.TryGetValue(job.Source, location) = False Then Continue For
                If IsNothing(location) Then Continue For

                Dim sourceDate = GetSourceFileDate(location)
                Dim targetDate = IO.File.GetLastWriteTime(job.TargetFullPath)

                If sourceDate > targetDate Then
                    newerMaterialJobs.Add(job)
                End If
            End If
        Next

        Dim totalConflicts = newerTextureJobs.Count + newerMaterialJobs.Count
        If totalConflicts = 0 Then Exit Sub

        Dim msg = $"{totalConflicts} cloned file(s) appear to be outdated " &
                  "(the source has been modified since the last clone)." & vbCrLf &
                  "Do you want to overwrite them?"
        Dim result = MessageBox.Show(msg, "Outdated files detected",
                                     MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If result <> DialogResult.Yes Then Exit Sub

        For Each job In newerTextureJobs
            job.NeedsWrite = True
            job.OverwriteApproved = True
        Next

        For Each job In newerMaterialJobs
            job.NeedsWrite = True
            job.OverwriteApproved = True
        Next
    End Sub

    Private Shared Sub CommitTextureJobs(plan As ClonePlan, overwrite As Boolean)
        Dim pending = plan.TextureJobs.Values.Where(Function(pf) pf.NeedsWrite AndAlso pf.Succeeded).ToList
        If pending.Count = 0 Then Exit Sub

        Dim packedSources = pending.
            Where(Function(pf)
                      If FilesDictionary_class.Dictionary.ContainsKey(pf.SourceKey) = False Then Return False
                      Return FilesDictionary_class.Dictionary(pf.SourceKey).IsLosseFile = False
                  End Function).
            Select(Function(pf) pf.SourceKey)

        Dim prefetchedPackedBytes = PrefetchDictionaryFiles(packedSources)

        For Each job In pending
            Dim location As FilesDictionary_class.File_Location = Nothing
            FilesDictionary_class.Dictionary.TryGetValue(job.SourceKey, location)
            If IsNothing(location) Then Continue For
            If location.IsLosseFile Then
                Dim sourceLooseFile As String = IO.Path.Combine(FilesDictionary_class.FO4Path, location.FullPath)
                Dim sourceFull As String = IO.Path.GetFullPath(sourceLooseFile)
                Dim targetFull As String = IO.Path.GetFullPath(job.TargetFullPath)

                If sourceFull.Equals(targetFull, StringComparison.OrdinalIgnoreCase) Then
                    RegisterGeneratedDictionaryFile(TexturesPrefix & job.TargetRelative)
                    Continue For
                End If
            End If

            If IO.Directory.Exists(IO.Path.GetDirectoryName(job.TargetFullPath)) = False Then
                IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(job.TargetFullPath))
            End If

            ' ⛔ Acá NO va un `IO.File.Delete(job.TargetFullPath)` antes de escribir: bajo Mod Organizer
            ' el borrado saca el archivo del árbol virtual y lo que se escriba después es un archivo
            ' NUEVO, que cae en la carpeta `overwrite` en vez de quedar en el mod. Se sobrescribe en el
            ' lugar, que es lo que hacen las dos ramas de abajo por `EscrituraEnElLugar`.
            If IO.File.Exists(job.TargetFullPath) Then
                If overwrite = False AndAlso job.OverwriteApproved = False Then
                    RegisterGeneratedDictionaryFile(TexturesPrefix & job.TargetRelative)
                    Continue For
                End If
            End If

            ' ⛔⛔ NI `IO.File.Copy(..., True)` NI `IO.File.WriteAllBytes`. Las dos primitivas piden
            ' CREATE_ALWAYS, y CREATE_ALWAYS sobre un destino con FILE_ATTRIBUTE_HIDDEN devuelve
            ' ERROR_ACCESS_DENIED — el atributo lo dejan los sincronizadores (OneDrive) y los
            ' desempaquetadores. Medido en net8.0.30: las DOS tiran `UnauthorizedAccessException` (el
            ' `WriteAllBytes` también, que parecía sano). Y `File.Copy` PROPAGA el atributo del origen al
            ' destino nuevo, así que un solo suelto oculto envenena su clon y rompe la corrida siguiente.
            ' La ley ya estaba escrita y no se inventa una segunda: `EscrituraEnElLugar` documenta esta
            ' misma trampa en Ba2_Bsa_Library\EscrituraEnElLugar.vb:30-32 y la resuelve con OpenOrCreate +
            ' SetLength(0), que escribe igual y CONSERVA el atributo (no le saca el oculto a un archivo
            ' del usuario, que sería una ley nueva). `WriteMaterialJob` ya venía por esta puerta.
            If location.IsLosseFile Then
                Dim sourceLooseFile As String = IO.Path.Combine(FilesDictionary_class.FO4Path, location.FullPath)
                ' `reintentos:=1` conserva el fallo INMEDIATO que tenía el `Copy`: acá son cientos de
                ' archivos por corrida y el valor por defecto (10 x 200 ms) costaría ~1,9 s POR archivo
                ' tomado. Medido: 0 ms con 1 reintento, 1861 ms con los de fábrica, 2 ms el `Copy` viejo.
                ' ⚠️ CAMBIO DE CONDUCTA declarado: con un ORIGEN VACÍO el `Copy` dejaba un destino de 0
                ' bytes (medido); `VolcarEncima` se niega y deja el destino INTACTO. Es la misma ley que
                ' la rama de abajo ya aplica con su `Throw` cuando el origen no tiene bytes.
                '
                ' ⛔ `sincronizar:=False` ES UN OPT-OUT EXPLÍCITO DEL DEFAULT, y por eso lleva su motivo.
                ' `VolcarEncima` defaultea en True porque sus otros llamadores BORRAN la otra copia apenas
                ' vuelve la llamada (el packer borra el `.new`, el exportador de FOMOD el `.tmp`, el "move
                ' project" el `.osp` origen): ahí el destino pasa a ser el único ejemplar y sin el flush un
                ' corte de luz se lleva los dos. ESTE camino no es ese: el origen es el suelto del juego,
                ' que NO se borra ni se toca — si el clon se pierde, se vuelve a clonar. Y el costo sí se
                ' nota acá: el flush son +2,66 a +4,53 ms POR LLAMADA (medido en `Escribir`) y esto son
                ' CIENTOS de archivos por corrida, el mismo régimen que ya justificó el `reintentos:=1` de
                ' arriba. Salida regenerable, sin otra copia que borrar ⇒ no sincroniza.
                BSA_BA2_Library_DLL.EscrituraEnElLugar.VolcarEncima(sourceLooseFile, job.TargetFullPath,
                                                                   reintentos:=1, sincronizar:=False)
            Else
                Dim bytes As Byte() = Nothing
                prefetchedPackedBytes.TryGetValue(job.SourceKey, bytes)

                If IsNothing(bytes) OrElse bytes.Length = 0 Then
                    bytes = location.GetBytes()
                End If

                If IsNothing(bytes) OrElse bytes.Length = 0 Then
                    Throw New Exception("Cannot copy texture: " & job.SourceKey)
                End If

                BSA_BA2_Library_DLL.EscrituraEnElLugar.Escribir(job.TargetFullPath,
                                                                Sub(fs) fs.Write(bytes, 0, bytes.Length))
            End If

            Dim sourceDate = GetSourceFileDate(location)
            If sourceDate > Date.MinValue Then
                IO.File.SetLastWriteTime(job.TargetFullPath, sourceDate)
            End If

            RegisterGeneratedDictionaryFile("Textures\" & job.TargetRelative)
        Next
    End Sub

    ' ⛔ ACÁ VIVÍA UNA SEGUNDA COPIA DE `SerializarMaterial`, Y SE FUE. La ley —por qué no se llama a
    ' `BaseMaterialFile.Save(FileStream)` de MaterialLib, que cierra un stream que no es suyo, y por qué
    ' se entra por `Serialize(BinaryWriter)` con `leaveOpen:=True`— tiene UNA sola casa:
    ' `FO4_Base_Library.FO4UnifiedMaterial_Class.SerializarMaterial`. Los dos llamadores de este archivo
    ' (WriteMaterialJob, más abajo) ya apuntan allá; esta copia había quedado sin un solo llamador —
    ' verificado por censo sobre todo el árbol, incluidos Tools\.
    ' Dos implementaciones de una misma ley es exactamente lo que el workspace prohíbe: divergen en
    ' silencio y después hay que medir cuál de las dos corrió.

    Private Shared Sub WriteMaterialJob(job As MaterialJob, overwrite As Boolean, saveAction As Action(Of Stream))
        If IO.Directory.Exists(IO.Path.GetDirectoryName(job.TargetFullPath)) = False Then
            IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(job.TargetFullPath))
        End If

        If IO.File.Exists(job.TargetFullPath) Then
            If overwrite = False AndAlso job.OverwriteApproved = False Then
                RegisterGeneratedDictionaryFile(MaterialsPrefix & job.TargetReference)
                Exit Sub
            End If
            ' ⛔ Sin `IO.File.Delete` acá: bajo Mod Organizer el borrado saca el archivo del mod y el
            ' `FileMode.Create` de abajo escribiría uno nuevo en `overwrite`. Truncar en el lugar cae
            ' sobre el archivo del mod, que es lo que se quiere.
        End If

        BSA_BA2_Library_DLL.EscrituraEnElLugar.Escribir(job.TargetFullPath, Sub(fs) saveAction(fs))

        RegisterGeneratedDictionaryFile("Materials\" & job.TargetReference)
    End Sub
    Private Shared Function BuildClonedMaterialRelativePath(source As String, relative As String) As String
        If relative.StartsWith("ManoloCloned", StringComparison.OrdinalIgnoreCase) OrElse
       relative.StartsWith("ManoloMods", StringComparison.OrdinalIgnoreCase) Then
            Return relative + IO.Path.GetFileName(source)
        End If

        Return "ManoloCloned\" + relative + IO.Path.GetFileName(source)
    End Function
    Private Shared Sub RegisterGeneratedDictionaryFile(fullPath As String)
        Dim normalized As String = fullPath.Correct_Path_Separator
        Dim location As New FilesDictionary_class.File_Location With {
        .BA2File = "",
        .Index = -1,
        .FullPath = normalized,
        .FileDate = Date.Now
    }

        If FilesDictionary_class.TryAddDictionaryEntry(normalized, location) = False Then
            If location.FullPath.Contains("ManoloCloned\", StringComparison.OrdinalIgnoreCase) = False AndAlso
           location.FullPath.Contains("ManoloMods\", StringComparison.OrdinalIgnoreCase) = False Then
#If DEBUG Then
                Debugger.Break()
#End If
                Throw New Exception
            End If
        End If
    End Sub
    Private Shared Sub ApplyBGSMResolvedReferences(material As BGSM, job As MaterialJob)
        Dim value As String = Nothing
        If job.ResolvedTextureReferences.TryGetValue("NormalTexture", value) Then material.NormalTexture = value
        If job.ResolvedTextureReferences.TryGetValue("SmoothSpecTexture", value) Then material.SmoothSpecTexture = value
        If job.ResolvedTextureReferences.TryGetValue("GreyscaleTexture", value) Then material.GreyscaleTexture = value
        If job.ResolvedTextureReferences.TryGetValue("EnvmapTexture", value) Then material.EnvmapTexture = value
        If job.ResolvedTextureReferences.TryGetValue("FlowTexture", value) Then material.FlowTexture = value
        If job.ResolvedTextureReferences.TryGetValue("GlowTexture", value) Then material.GlowTexture = value
        If job.ResolvedTextureReferences.TryGetValue("DisplacementTexture", value) Then material.DisplacementTexture = value
        If job.ResolvedTextureReferences.TryGetValue("InnerLayerTexture", value) Then material.InnerLayerTexture = value
        If job.ResolvedTextureReferences.TryGetValue("LightingTexture", value) Then material.LightingTexture = value
        If job.ResolvedTextureReferences.TryGetValue("SpecularTexture", value) Then material.SpecularTexture = value
        If job.ResolvedTextureReferences.TryGetValue("WrinklesTexture", value) Then material.WrinklesTexture = value
        If job.ResolvedTextureReferences.TryGetValue("DistanceFieldAlphaTexture", value) Then material.DistanceFieldAlphaTexture = value
        If job.ResolvedTextureReferences.TryGetValue("DiffuseTexture", value) Then material.DiffuseTexture = value
        If job.RootMaterialSource <> "" AndAlso job.RootMaterialResolved <> "" Then
            material.RootMaterialPath = job.RootMaterialResolved
        End If
    End Sub

    Private Shared Sub ApplyBGEMResolvedReferences(material As BGEM, job As MaterialJob)
        Dim value As String = Nothing
        If job.ResolvedTextureReferences.TryGetValue("NormalTexture", value) Then material.NormalTexture = value
        If job.ResolvedTextureReferences.TryGetValue("BaseTexture", value) Then material.BaseTexture = value
        If job.ResolvedTextureReferences.TryGetValue("EnvmapMaskTexture", value) Then material.EnvmapMaskTexture = value
        If job.ResolvedTextureReferences.TryGetValue("EnvmapTexture", value) Then material.EnvmapTexture = value
        If job.ResolvedTextureReferences.TryGetValue("GrayscaleTexture", value) Then material.GrayscaleTexture = value
        If job.ResolvedTextureReferences.TryGetValue("LightingTexture", value) Then material.LightingTexture = value
        If job.ResolvedTextureReferences.TryGetValue("GlowTexture", value) Then material.GlowTexture = value
        If job.ResolvedTextureReferences.TryGetValue("SpecularTexture", value) Then material.SpecularTexture = value
    End Sub

    Private Shared Sub CommitMaterialJobs(plan As ClonePlan, overwrite As Boolean)
        Dim pending = plan.MaterialJobs.Values.Where(Function(pf) pf.NeedsWrite AndAlso pf.Succeeded).ToList
        If pending.Count = 0 Then Exit Sub

        For Each job In pending
            Select Case job.Extension
                Case ".bgsm"
                    ' Read and written as the engine reads it (MaterialFileReader): a raw blend pair and the colours' floats go back verbatim.
                    Dim lectura = MaterialFileReader.Leer(FilesDictionary_class.GetBytes(job.Source), GetType(BGSM))
                    Dim material = DirectCast(lectura.Material, BGSM)

                    ApplyBGSMResolvedReferences(material, job)

                    WriteMaterialJob(job, overwrite, Sub(fs) MaterialFileReader.Escribir(material, lectura.BlendCrudo, fs, lectura.FlotantesDeColor, lectura.EsJson))
                    Dim aviso = lectura.AvisoAlGuardar(job.Source)
                    If aviso IsNot Nothing Then plan.AvisosDeMaterial.Add((job.Source, aviso))

                Case ".bgem"
                    Dim lectura = MaterialFileReader.Leer(FilesDictionary_class.GetBytes(job.Source), GetType(BGEM))
                    Dim material = DirectCast(lectura.Material, BGEM)

                    ApplyBGEMResolvedReferences(material, job)

                    WriteMaterialJob(job, overwrite, Sub(fs) MaterialFileReader.Escribir(material, lectura.BlendCrudo, fs, lectura.FlotantesDeColor, lectura.EsJson))
                    Dim aviso = lectura.AvisoAlGuardar(job.Source)
                    If aviso IsNot Nothing Then plan.AvisosDeMaterial.Add((job.Source, aviso))

                Case Else
                    Throw New Exception
            End Select

            If IO.File.Exists(job.TargetFullPath) Then
                Dim location As FilesDictionary_class.File_Location = Nothing
                If FilesDictionary_class.Dictionary.TryGetValue(job.Source, location) Then
                    Dim sourceDate = GetSourceFileDate(location)
                    If sourceDate > Date.MinValue Then
                        IO.File.SetLastWriteTime(job.TargetFullPath, sourceDate)
                    End If
                End If
            End If
        Next
    End Sub

    Private Shared Sub ApplyShapeBindings(plan As ClonePlan)
        For Each binding In plan.Bindings
            Dim finalName As String = binding.FallbackShaderMaterialName

            If binding.MaterialSourceKey <> "" Then
                Dim job As MaterialJob = Nothing
                If plan.MaterialJobs.TryGetValue(binding.MaterialSourceKey, job) Then
                    finalName = job.FinalReference
                End If
            End If

            SetShaderMaterialName(binding.Shader, finalName)
        Next
    End Sub

    Private Shared Function IsMaterialAlreadyClonedReference(materialName As String) As Boolean
        Dim normalized = NormalizeMaterialReference(materialName)
        If String.IsNullOrWhiteSpace(normalized) Then Return True
        If normalized.StartsWith("ManoloCloned\", StringComparison.OrdinalIgnoreCase) Then Return True
        If normalized.StartsWith("ManoloMods\", StringComparison.OrdinalIgnoreCase) Then Return True
        Return False
    End Function

    ''' <summary>Sirve igual para materiales y para texturas: el criterio es el mismo (suelto, o dentro de
    ''' un BA2 que el usuario habilitó a clonar). Tener dos copias sincronizadas de esto es exactamente la
    ''' clase de duplicación que después diverge.</summary>
    Private Shared Function IsCloneEligibleSourceKey(key As String) As Boolean
        If key = "" Then Return False
        Dim location As FilesDictionary_class.File_Location = Nothing
        If FilesDictionary_class.Dictionary.TryGetValue(key, location) = False Then Return False
        If IsNothing(location) Then Return False

        Return location.IsLosseFile OrElse WM_Config.Allowed_To_Clone(location.BA2File)
    End Function

    ''' <summary>Una ranura ya clonada: su path normalizado no cambia al pasarlo por
    ''' BuildClonedTextureRelativePath, que es no-op cuando ya contiene ManoloCloned/ManoloMods.</summary>
    Private Shared Function IsTextureAlreadyClonedReference(textureName As String) As Boolean
        Dim normalized = NormalizeTextureReference(textureName)
        If String.IsNullOrWhiteSpace(normalized) Then Return True
        Return normalized.Equals(BuildClonedTextureRelativePath(textureName), StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Ranuras inline que todavía necesitan clone. Incluye el clon ROTO REPARABLE (apunta a
    ''' ManoloCloned, el archivo no está, pero el original sí). El clon roto IRRECUPERABLE NO entra acá a
    ''' propósito: sale por IsCloneEligibleSourceKey y lo levanta GetUnrecoverableInlineTextures, que es
    ''' donde se le avisa al usuario.
    ''' `stopAtFirst` existe porque GetShapesMissingCloneMaterial sólo necesita un booleano y corre en la
    ''' carga de TODOS los proyectos con Deep Analize.</summary>
    Private Shared Function GetPendingInlineTextureKeys(nif As Nifcontent_Class_Manolo, shad As INiShader,
                                                        Optional stopAtFirst As Boolean = False) As List(Of String)
        Dim pending As New List(Of String)
        Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each slot In EnumerateInlineTextureSlots(nif, shad, Nothing)
            Dim sourceRef As String = ResolveTextureCloneRepairReference(slot.Original)
            Dim sourceKey As String = BuildTextureDictionaryKey(sourceRef)
            If Not IsCloneEligibleSourceKey(sourceKey) Then Continue For

            ' Ya clonada Y el archivo está ⇒ nada que hacer. Si el archivo NO está,
            ' ResolveTextureCloneRepairReference devolvió el ORIGINAL, o sea que sourceRef difiere de la
            ' normalizada de la ranura: ése es justamente el caso reparable.
            If IsTextureAlreadyClonedReference(slot.Original) AndAlso
               sourceRef.Equals(NormalizeTextureReference(slot.Original), StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            If seen.Add(sourceKey) Then pending.Add(sourceKey)
            If stopAtFirst Then Return pending
        Next
        Return pending
    End Function

    ''' <summary>Ranuras inline IRRECUPERABLES: apuntan a un clon NUESTRO que no está y cuyo original
    ''' tampoco. Gemelo exacto de IsBrokenCloneMissingOriginal para texturas, incluida la distinción entre
    ''' "original ausente" y "original no resoluble".
    ''' ⛔ Gateado por StartsWith(ManoloCloned\), igual que el gemelo: una textura simplemente NO INSTALADA
    ''' (mod desactivado) no es un clon roto, y reportarla llenaría el diálogo de ruido ajeno a esto.
    ''' Sin esto el usuario ve el outfit sin textura in-game y WM no le dice NADA, mientras que el MISMO
    ''' caso con un .bgsm sí se reporta. Esa asimetría era el agujero.</summary>
    Private Shared Function GetUnrecoverableInlineTextures(nif As Nifcontent_Class_Manolo,
                                                           shad As INiShader) As List(Of String)
        Dim broken As New List(Of String)
        For Each slot In EnumerateInlineTextureSlots(nif, shad, Nothing)
            Dim normalized As String = NormalizeTextureReference(slot.Original)
            If normalized = "" Then Continue For
            If Not normalized.StartsWith(WM_PackUnpack.CLONED_PREFIX, StringComparison.OrdinalIgnoreCase) Then Continue For
            If FilesDictionary_class.Dictionary.ContainsKey(BuildTextureDictionaryKey(normalized)) Then Continue For
            ' Si el original SÍ está es reparable ⇒ lo agarra GetPendingInlineTextureKeys, no va acá.
            If Not ResolveTextureCloneRepairReference(slot.Original).Equals(normalized, StringComparison.OrdinalIgnoreCase) Then Continue For

            Dim originalKey As String = BuildTextureDictionaryKey(normalized.Substring(WM_PackUnpack.CLONED_PREFIX.Length))
            Dim detail As String = BuildTextureDictionaryKey(normalized)
            If String.IsNullOrWhiteSpace(originalKey) Then
                detail &= " -> original source could not be resolved"
            Else
                detail &= " -> original missing: " & originalKey
            End If
            If Not broken.Contains(detail, StringComparer.OrdinalIgnoreCase) Then broken.Add(detail)
        Next
        Return broken
    End Function

    ''' <summary>
    ''' Shapes cuyo material aun necesita clone repair:
    ''' - referencia fuera de ManoloCloned/ManoloMods, o
    ''' - referencia a ManoloCloned faltante que puede reconstruirse desde el original.
    ''' Asume ShapeData ya cargado; si no lo está retorna lista vacía.
    ''' </summary>
    Public Shared Function GetShapesMissingCloneMaterial(project As SliderSet_Class) As List(Of Shape_class)
        Dim result As New List(Of Shape_class)
        If IsNothing(project) Then Return result
        If project.ShapeDataLoaded = False Then Return result

        For Each shap In project.Shapes
            If IsNothing(shap.RelatedNifShader) Then Continue For

            Dim materialName As String
            Try
                materialName = GetShaderMaterialName(shap.RelatedNifShader)
            Catch
                Continue For
            End Try

            ' ⭐ SIN ARCHIVO DE MATERIAL ⇒ lo pendiente son sus TEXTURAS. Antes esta shape salía por el
            ' `If repairSourceKey = "" Then Continue For` de más abajo y "fix un-cloned" no la veía nunca.
            '
            ' ⛔ Acá se ELIMINÓ un `If IsBrokenCloneMissingOriginal(...) Then Continue For` que estaba
            ' justo en este punto: con el predicado de IsInlineMaterialBinding esa condición implica
            ' inline por construcción (exige `directKey ∉ diccionario`, que ES su segunda ley), así que la
            ' rama quedaba INALCANZABLE — y un chequeo que no puede disparar es peor que nada. La
            ' población que excluía ahora se evalúa por sus texturas, que es lo único recuperable que le
            ' queda, y converge: si son clonables se reparan y sale; si no, IsCloneEligibleSourceKey da
            ' False y pending = 0. Su material ausente lo sigue reportando
            ' BuildCloneMaterialMissingOriginalIssue, que decide por su cuenta sin consultar el predicado.
            If IsInlineMaterialBinding(materialName) Then
                If GetPendingInlineTextureKeys(project.NIFContent, shap.RelatedNifShader, True).Count > 0 Then
                    result.Add(shap)
                End If
                Continue For
            End If

            Dim directKey As String = NormalizeMaterialSourceKey(materialName)
            Dim repairSourceKey As String = ResolveCloneRepairSourceKey(materialName)
            If repairSourceKey = "" Then Continue For

            If IsMaterialAlreadyClonedReference(materialName) AndAlso
               directKey.Equals(repairSourceKey, StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            If Not IsCloneEligibleSourceKey(repairSourceKey) Then Continue For

            result.Add(shap)
        Next

        Return result
    End Function

    Public Shared Function BuildCloneMaterialMissingOriginalIssue(project As SliderSet_Class) As ProjectLoadIssue
        If IsNothing(project) Then Return Nothing
        If project.ShapeDataLoaded = False Then Return Nothing

        Dim osp = project.ParentOSP
        Dim shapeNames As New List(Of String)
        Dim materialPaths As New List(Of String)

        For Each shap In project.Shapes
            If IsNothing(shap.RelatedNifShader) Then Continue For

            Dim materialName As String
            Try
                materialName = GetShaderMaterialName(shap.RelatedNifShader)
            Catch
                Continue For
            End Try

            Dim details As New List(Of String)

            ' ⛔ ESTA RAMA ACUMULA Y NO CORTA, A PROPÓSITO. Si terminara en `Continue For`, la rama de
            ' material de abajo quedaría inalcanzable POR CULPA DE ESTA — IsBrokenCloneMissingOriginal
            ' implica inline por construcción — y una shape con el clon de .bgsm roto y las texturas sanas
            ' perdería su única señal accionable. Los dos motivos coexisten y se reportan juntos; los
            ' guards de duplicados de más abajo se encargan de que el nombre de la shape entre una vez.
            If IsInlineMaterialBinding(materialName) Then
                details.AddRange(GetUnrecoverableInlineTextures(project.NIFContent, shap.RelatedNifShader))
            End If

            Dim originalSourceKey As String = ""
            If IsBrokenCloneMissingOriginal(materialName, originalSourceKey) Then
                Dim brokenCloneKey = NormalizeMaterialSourceKey(materialName)
                Dim detail = brokenCloneKey
                If String.IsNullOrWhiteSpace(detail) Then
                    detail = NormalizeMaterialReference(materialName)
                End If

                If String.IsNullOrWhiteSpace(originalSourceKey) = False Then
                    detail &= " -> original missing: " & originalSourceKey
                Else
                    detail &= " -> original source could not be resolved"
                End If

                details.Add(detail)
            End If

            If details.Count = 0 Then Continue For

            If String.IsNullOrWhiteSpace(shap.Nombre) = False AndAlso
               Not shapeNames.Contains(shap.Nombre, StringComparer.OrdinalIgnoreCase) Then
                shapeNames.Add(shap.Nombre)
            End If

            For Each detail In details
                If Not materialPaths.Contains(detail, StringComparer.OrdinalIgnoreCase) Then
                    materialPaths.Add(detail)
                End If
            Next
        Next

        If shapeNames.Count = 0 Then Return Nothing

        shapeNames.Sort(StringComparer.OrdinalIgnoreCase)
        materialPaths.Sort(StringComparer.OrdinalIgnoreCase)

        Return New ProjectLoadIssue With {
            .Kind = ProjectLoadIssueKind.CloneMaterialSourceMissing,
            .OspFile = If(osp?.Filename, "").Correct_Path_Separator,
            .PackName = If(osp?.Nombre, ""),
            .ProjectName = If(project.Nombre, ""),
            .Message = $"{shapeNames.Count} shape(s) point to missing ManoloCloned materials or textures and the original source is not available, so clone repair was skipped.",
            .ShapeNames = shapeNames,
            .MaterialPaths = materialPaths,
            .SourceSlider = project,
            .SourceOsp = osp
        }
    End Function

    ''' <summary>Ola 7h round 4g (user decision): the clone wrote materials read partial or with the engine's defaults, as they were
    ''' read; the issue carries each one's warning (MaterialFileReader.AvisoAlGuardar, the one producer).</summary>
    Private Shared Function BuildMaterialSavedWithEngineDefaultsIssue(project As SliderSet_Class, avisos As List(Of (Fuente As String, Aviso As String))) As ProjectLoadIssue
        Dim osp = project.ParentOSP
        Return New ProjectLoadIssue With {
            .Kind = ProjectLoadIssueKind.MaterialSavedWithEngineDefaults,
            .OspFile = If(osp?.Filename, "").Correct_Path_Separator,
            .PackName = If(osp?.Nombre, ""),
            .ProjectName = If(project.Nombre, ""),
            .Message = String.Join(vbCrLf, avisos.Select(Function(a) a.Aviso)),
            .MaterialPaths = avisos.Select(Function(a) a.Fuente).ToList(),
            .SourceSlider = project,
            .SourceOsp = osp
        }
    End Function

    Public Shared Function BuildCloneMaterialPendingIssue(project As SliderSet_Class) As ProjectLoadIssue
        If IsNothing(project) Then Return Nothing

        Dim pending = GetShapesMissingCloneMaterial(project)
        If pending.Count = 0 Then Return Nothing

        Dim osp = project.ParentOSP

        Dim shapeNames = pending.
            Select(Function(s) s.Nombre).
            Where(Function(n) Not String.IsNullOrWhiteSpace(n)).
            Distinct(StringComparer.OrdinalIgnoreCase).
            OrderBy(Function(n) n, StringComparer.OrdinalIgnoreCase).
            ToList()

        Dim materialPaths As New List(Of String)
        For Each shap In pending
            Dim materialName As String
            Try
                materialName = GetShaderMaterialName(shap.RelatedNifShader)
            Catch
                Continue For
            End Try
            ' Sin archivo de material lo que hay para listar son las TEXTURAS: ResolveCloneRepairSourceKey
            ' devolvería "" y la shape aparecía en el diálogo sin ninguna ruta al lado.
            If IsInlineMaterialBinding(materialName) Then
                For Each key In GetPendingInlineTextureKeys(project.NIFContent, shap.RelatedNifShader)
                    If Not materialPaths.Contains(key, StringComparer.OrdinalIgnoreCase) Then materialPaths.Add(key)
                Next
                Continue For
            End If

            Dim normalized = ResolveCloneRepairSourceKey(materialName)
            If String.IsNullOrWhiteSpace(normalized) Then Continue For
            If Not materialPaths.Contains(normalized, StringComparer.OrdinalIgnoreCase) Then materialPaths.Add(normalized)
        Next
        materialPaths.Sort(StringComparer.OrdinalIgnoreCase)

        Return New ProjectLoadIssue With {
            .Kind = ProjectLoadIssueKind.CloneMaterialPending,
            .OspFile = If(osp?.Filename, "").Correct_Path_Separator,
            .PackName = If(osp?.Nombre, ""),
            .ProjectName = If(project.Nombre, ""),
            .Message = $"{pending.Count} shape(s) need clone material repair.",
            .ShapeNames = shapeNames,
            .MaterialPaths = materialPaths,
            .SourceSlider = project,
            .SourceOsp = osp
        }
    End Function
End Class
Public Enum ProjectLoadInteractionMode
    Silent
    CollectIssues
    Interactive
End Enum

Public Enum ProjectLoadIssueKind
    OspReadError
    ProjectValidationError
    ShapeDataReadError
    CloneMaterialSourceMissing
    CloneMaterialPending
    ''' <summary>Merge renombró una shape del proyecto entrante pero su XML de HDT-SMP no se pudo parsear: la física de esa
    ''' shape quedó atada al nombre viejo.</summary>
    PhysicsXmlNotRenamed
    ''' <summary>Ola 7h round 4g: the clone wrote a material that was read partial or with the engine's defaults, as it was read (a
    ''' WARNING: MaterialFileReader.AvisoAlGuardar).</summary>
    MaterialSavedWithEngineDefaults
End Enum

Public Class ProjectLoadIssue
    Public Property Kind As ProjectLoadIssueKind
    Public Property OspFile As String = ""
    Public Property PackName As String = ""
    Public Property ProjectName As String = ""
    Public Property Message As String = ""
    Public Property ShapeNames As New List(Of String)
    Public Property MaterialPaths As New List(Of String)
    Public Property ProjectSignature As String = ""
    Public Property ShapeDataSignature As String = ""
    Public Property SourceSlider As SliderSet_Class
    Public Property SourceOsp As OSP_Project_Class

    Public ReadOnly Property IssueKey As String
        Get
            Return String.Join("|",
                               CInt(Kind).ToString(CultureInfo.InvariantCulture),
                               OspFile.Correct_Path_Separator,
                               PackName,
                               ProjectName,
                               Message,
                               String.Join(";", ShapeNames.OrderBy(Function(name) name, StringComparer.OrdinalIgnoreCase)),
                               String.Join(";", MaterialPaths.OrderBy(Function(path) path, StringComparer.OrdinalIgnoreCase)))
        End Get
    End Property
End Class

Public Class ProjectLoadContext
    Public Property InteractionMode As ProjectLoadInteractionMode = ProjectLoadInteractionMode.Silent
    Public Property AnalyzeCloneMaterials As Boolean = False
    Public Property Issues As New List(Of ProjectLoadIssue)

    Public Shared Function CreateSilent(Optional analyzeCloneMaterials As Boolean = False) As ProjectLoadContext
        Return New ProjectLoadContext With {
            .InteractionMode = ProjectLoadInteractionMode.Silent,
            .AnalyzeCloneMaterials = analyzeCloneMaterials
        }
    End Function

    Public Shared Function CreateCollectOnly(Optional analyzeCloneMaterials As Boolean = False) As ProjectLoadContext
        Return New ProjectLoadContext With {
            .InteractionMode = ProjectLoadInteractionMode.CollectIssues,
            .AnalyzeCloneMaterials = analyzeCloneMaterials
        }
    End Function

    Public Shared Function CreateInteractive(Optional analyzeCloneMaterials As Boolean = False) As ProjectLoadContext
        Return New ProjectLoadContext With {
            .InteractionMode = ProjectLoadInteractionMode.Interactive,
            .AnalyzeCloneMaterials = analyzeCloneMaterials
        }
    End Function

    Public Function CloneWith(Optional interactionMode As ProjectLoadInteractionMode? = Nothing,
                              Optional analyzeCloneMaterials As Boolean? = Nothing) As ProjectLoadContext
        Return New ProjectLoadContext With {
            .InteractionMode = If(interactionMode, Me.InteractionMode),
            .AnalyzeCloneMaterials = If(analyzeCloneMaterials, Me.AnalyzeCloneMaterials),
            .Issues = Me.Issues
        }
    End Function
End Class

Public Class OSP_Project_Class
    Public Property SliderSets As New List(Of SliderSet_Class)
    Public Property LastLoadIssues As New List(Of ProjectLoadIssue)
    Public xml As New XmlDocument
    Private Shared ReadOnly LoadedShapeDataSlots As New List(Of SliderSet_Class)
    ''' <summary>The lock of the loaded projects' list: the memory limit chooses a project and unloads it under it, and a view that starts
    ''' drawing one says so under it (WM_RenderExtensions.KeepShown).</summary>
    Friend Shared ReadOnly LoadedShapeDataSlotsSync As New Object()

    Public Shared Sub ForgetLoadedShapeDataSlot(slider As SliderSet_Class)
        If IsNothing(slider) Then Exit Sub

        SyncLock LoadedShapeDataSlotsSync
            LoadedShapeDataSlots.Remove(slider)
        End SyncLock
    End Sub
    Public Shared Property Default_Memory As Integer = 3
    Public Shared Property Default_Memory_Pause As Boolean = False
    ''' <summary><paramref name="slider"/> is the last one loaded, and the oldest ones over Default_Memory are unloaded. One a preview draws
    ''' (WM_RenderExtensions.ShownInAPreview: its meshes read its NIF) is neither unloaded nor counted; it keeps its place in the list, so
    ''' once off the screen it is like any other. Any thread.</summary>
    Public Shared Sub RememberLoadedShapeDataSlot(slider As SliderSet_Class)
        If IsNothing(slider) Then Exit Sub

        SyncLock LoadedShapeDataSlotsSync
            LoadedShapeDataSlots.Remove(slider)
            LoadedShapeDataSlots.Add(slider)
            If Not Default_Memory_Pause Then
                Dim offScreen = LoadedShapeDataSlots.Where(Function(x) Not WM_RenderExtensions.ShownInAPreview(x)).ToList()
                For Each evicted In offScreen.Take(offScreen.Count - Default_Memory).Where(Function(x) x IsNot slider)
                    LoadedShapeDataSlots.Remove(evicted)
                    evicted.UnloadShapeData(False)
                Next
            End If
        End SyncLock

    End Sub

    ''' <summary>E8 (23-dic): descarga los proyectos cargados, salvo <paramref name="menos"/>, con alguna shape cuyo material es uno de
    ''' <paramref name="materiales"/> (claves del diccionario) recien escrito: tienen el material viejo en memoria y se releen al pedirlos. Una vista que
    ''' muestra uno suelta su escena (UnloadShapeData).</summary>
    Public Shared Sub DescargarLosQueUsan(materiales As ICollection(Of String), menos As SliderSet_Class)
        Dim cargados As List(Of SliderSet_Class)
        SyncLock LoadedShapeDataSlotsSync
            cargados = LoadedShapeDataSlots.Where(Function(x) x IsNot menos).ToList()
        End SyncLock
        For Each p In cargados
            Dim nif = p.NIFContent
            If nif.GetShapes().Any(Function(s) materiales.Contains(MaterialsPrefix & nif.NifMaterialPath(s))) Then p.UnloadShapeData(False)
        Next
    End Sub

    Private YaEstan As New List(Of SliderSet_Class)

    Private Shared Function EnsureLoadContext(context As ProjectLoadContext,
                                              Optional defaultMode As ProjectLoadInteractionMode = ProjectLoadInteractionMode.Interactive,
                                              Optional analyzeCloneMaterials As Boolean = False) As ProjectLoadContext
        If Not IsNothing(context) Then Return context

        Select Case defaultMode
            Case ProjectLoadInteractionMode.CollectIssues
                Return ProjectLoadContext.CreateCollectOnly(analyzeCloneMaterials)
            Case ProjectLoadInteractionMode.Interactive
                Return ProjectLoadContext.CreateInteractive(analyzeCloneMaterials)
            Case Else
                Return ProjectLoadContext.CreateSilent(analyzeCloneMaterials)
        End Select
    End Function

    Private Shared Function BuildIssueForOspRead(ospPath As String, message As String) As ProjectLoadIssue
        Return New ProjectLoadIssue With {
            .Kind = ProjectLoadIssueKind.OspReadError,
            .OspFile = If(ospPath, "").Correct_Path_Separator,
            .PackName = IO.Path.GetFileNameWithoutExtension(If(ospPath, "")),
            .ProjectName = "",
            .Message = message
        }
    End Function

    Private Shared Function BuildIssueForProjectValidation(slider As SliderSet_Class, projectName As String, message As String) As ProjectLoadIssue
        Dim osp = If(slider?.ParentOSP, Nothing)
        Return New ProjectLoadIssue With {
            .Kind = ProjectLoadIssueKind.ProjectValidationError,
            .OspFile = If(osp?.Filename, "").Correct_Path_Separator,
            .PackName = If(osp?.Nombre, ""),
            .ProjectName = projectName,
            .Message = message,
            .ProjectSignature = If(slider?.LastProjectFileSignature, ""),
            .SourceSlider = slider,
            .SourceOsp = osp
        }
    End Function

    Private Shared Function BuildIssueForShapeData(slider As SliderSet_Class, message As String, currentProjectSignature As String, currentShapeDataSignature As String) As ProjectLoadIssue
        Dim osp = If(slider?.ParentOSP, Nothing)
        Return New ProjectLoadIssue With {
            .Kind = ProjectLoadIssueKind.ShapeDataReadError,
            .OspFile = If(osp?.Filename, "").Correct_Path_Separator,
            .PackName = If(osp?.Nombre, ""),
            .ProjectName = If(slider?.Nombre, ""),
            .Message = message,
            .ProjectSignature = currentProjectSignature,
            .ShapeDataSignature = currentShapeDataSignature,
            .SourceSlider = slider,
            .SourceOsp = osp
        }
    End Function

    ''' <summary>
    ''' Delegate que el form principal cablea en Load para que los issues Interactive
    ''' se muestren con el dialog bonito (ShowLoadIssuesDialog) en vez del MsgBox legacy.
    ''' Si no esta seteado (ej: tests, tools CLI), cae al fallback de MsgBox.
    ''' </summary>
    Public Shared Property InteractiveIssueDisplay As Action(Of ProjectLoadIssue) = Nothing

    ''' <summary>
    ''' Delegate para mostrar un batch de issues agregados (BuildingForm, etc.).
    ''' Cableado por el form principal al mismo ShowLoadIssuesDialog. Los callers
    ''' que acumulen issues durante un flujo largo (build, import, etc.) pueden
    ''' invocarlo al final con la lista completa en vez de disparar N dialogs.
    ''' </summary>
    Public Shared Property InteractiveIssueBatchDisplay As Action(Of IReadOnlyList(Of ProjectLoadIssue)) = Nothing

    Private Shared Sub ShowInteractiveIssue(issue As ProjectLoadIssue)
        If IsNothing(issue) OrElse issue.Kind = ProjectLoadIssueKind.CloneMaterialPending Then Exit Sub

        Dim handler = InteractiveIssueDisplay
        If handler IsNot Nothing Then
            Try
                handler.Invoke(issue)
                Return
            Catch
                ' Si el handler falla por cualquier razon, cae al fallback MsgBox
            End Try
        End If

        Dim text As String
        Select Case issue.Kind
            Case ProjectLoadIssueKind.OspReadError
                text = "Error reading OSP: " & issue.OspFile & " " & issue.Message
            Case ProjectLoadIssueKind.ProjectValidationError
                text = "Error reading project: " & issue.ProjectName & " " & issue.Message
            Case ProjectLoadIssueKind.CloneMaterialSourceMissing
                text = "Clone material repair skipped for project: " & issue.ProjectName & " " & issue.Message
            Case ProjectLoadIssueKind.PhysicsXmlNotRenamed
                text = "Physics not updated for project: " & issue.ProjectName & " " & issue.Message
            Case ProjectLoadIssueKind.MaterialSavedWithEngineDefaults
                MsgBox(issue.Message, vbExclamation Or vbOKOnly, "Warning")
                Return
            Case Else
                text = "Error reading shapedata from project: " & issue.ProjectName & " " & issue.Message
        End Select

        MsgBox(text, vbCritical Or vbOKOnly, "Error")
    End Sub

    Friend Shared Sub ReportLoadIssue(context As ProjectLoadContext, issue As ProjectLoadIssue)
        If IsNothing(issue) Then Exit Sub

        Dim effectiveContext = EnsureLoadContext(context)
        If effectiveContext.InteractionMode <> ProjectLoadInteractionMode.Silent Then
            If effectiveContext.Issues Is Nothing Then effectiveContext.Issues = New List(Of ProjectLoadIssue)
            If effectiveContext.Issues.Any(Function(existing) existing.IssueKey = issue.IssueKey) = False Then
                effectiveContext.Issues.Add(issue)
            End If
        End If

        If effectiveContext.InteractionMode = ProjectLoadInteractionMode.Interactive Then
            ShowInteractiveIssue(issue)
        End If
    End Sub

    Sub New(Osd_File As String, Deep_Analize As Boolean, Optional context As ProjectLoadContext = Nothing, Optional onSliderProcessed As Action = Nothing)
        Dim loadContext = EnsureLoadContext(context, ProjectLoadInteractionMode.CollectIssues)
        Try
            xml.Load(Osd_File)
            Lee_Slidersets(Deep_Analize, loadContext, onSliderProcessed)
        Catch ex As Exception
            ReportLoadIssue(loadContext, BuildIssueForOspRead(Osd_File, ex.Message))
        Finally
            LastLoadIssues = loadContext.Issues.ToList()
        End Try
    End Sub
    Sub New()
        Try
            Dim xmlDoc As New XmlDocument()
            Dim xmlDeclaration As XmlDeclaration = xmlDoc.CreateXmlDeclaration("1.0", "UTF-8", Nothing)
            xmlDoc.AppendChild(xmlDeclaration)
            Dim root As XmlElement = xmlDoc.CreateElement("SliderSetInfo")
            root.SetAttribute("version", "1")
            root.SetAttribute("ManoloPack", "false")
            xmlDoc.AppendChild(root)
            xml = xmlDoc
        Catch ex As Exception
            MsgBox("Error Creating OSP:", "Error")
        End Try
    End Sub
    Sub Reload(Deep_Analize As Boolean, Optional context As ProjectLoadContext = Nothing)
        Dim loadContext = EnsureLoadContext(context, ProjectLoadInteractionMode.CollectIssues)
        Try
            xml.Load(Me.Filename)
            YaEstan = Me.SliderSets.ToList
            Lee_Slidersets(Deep_Analize, loadContext)
        Catch ex As Exception
            ReportLoadIssue(loadContext, BuildIssueForOspRead(Me.Filename, ex.Message))
        Finally
            LastLoadIssues = loadContext.Issues.ToList()
        End Try
    End Sub

    Public Shared Function Create_New(Filename As String, Overwrite_If_Exist As Boolean, ManoloPack As Boolean) As OSP_Project_Class
        If IO.File.Exists(Filename) AndAlso Overwrite_If_Exist = False Then
            MsgBox("Project name already exists, it will not be processed", vbCritical, "Duplicated")
            Return Nothing
        End If
        ' ⛔ NO `IO.File.CreateText`, aunque acá NO haya dato del usuario que perder (con
        ' Overwrite_If_Exist=False se retornó arriba, y con True el llamador ya pidió pisar). El motivo
        ' es el OTRO que documenta Ba2_Bsa_Library\EscrituraEnElLugar.vb: CREATE_ALWAYS sobre un destino
        ' con FILE_ATTRIBUTE_HIDDEN da ACCESS_DENIED, y un .osp oculto (OneDrive, desempaquetador) hacía
        ' fallar la creación del pack con un error que no nombra la causa. Va por `Escribir`, sin copia:
        ' el archivo o no existe, o el usuario autorizó pisarlo.
        Dim contenido As String =
            "<?xml version=" + Chr(34) + "1.0" + Chr(34) + " encoding=" + Chr(34) + "UTF-8" + Chr(34) + "?>" & vbCrLf &
            "<SliderSetInfo version=" + Chr(34) + " 1" + Chr(34) + " ManoloPack=" + Chr(34) + IIf(ManoloPack, "true", "false") + Chr(34) + ">" & vbCrLf &
            "</SliderSetInfo>" & vbCrLf
        EscribirTextoUtf8(Filename, contenido, conCopia:=False, conBom:=False)
        Return New OSP_Project_Class(Filename, True)
    End Function
    Public Function AddProject(ByRef Template As SliderSet_Class, Optional context As ProjectLoadContext = Nothing) As SliderSet_Class
        Dim Sliderset_Target = New SliderSet_Class(Me.xml.DocumentElement.AppendChild(Me.xml.ImportNode(Template.Nodo.Clone, True)), Me)
        Dim loadContext = If(context, ProjectLoadContext.CreateInteractive())
        If Load_and_CHeck_Project(Sliderset_Target, loadContext) = False OrElse Load_and_Check_Shapedata(Sliderset_Target, loadContext) = False Then
            If Not IsNothing(Sliderset_Target.Nodo) AndAlso Not IsNothing(Sliderset_Target.Nodo.ParentNode) Then
                Sliderset_Target.Nodo.ParentNode.RemoveChild(Sliderset_Target.Nodo)
            End If
            ' ⛔ EL NODO SE DESHACIA Y EL SLOT NO. Mismo agujero que en Merge_Proyecto: este camino
            ' limpiaba el XML pero dejaba el target anotado en `LoadedShapeDataSlots`. Ver alla el
            ' porque de que `Forget` sea seguro en los dos ramales del OrElse.
            ForgetLoadedShapeDataSlot(Sliderset_Target)
            Return Nothing
        End If
        SliderSets.Add(Sliderset_Target)
        Return Sliderset_Target
    End Function

    Public Sub RemoveProject(ByRef Target As SliderSet_Class)
        WM_RenderExtensions.ReleaseViewsOf(Target)
        Target.NIFContent.Clear()
        Target.Remove_DataShapeFiles()
        Me.xml.DocumentElement.RemoveChild(Target.Nodo)
        Me.SliderSets.Remove(Target)
        Save_Pack_As(Filename, True)

    End Sub
    ''' <summary><paramref name="lote"/> OPCIONAL: el `.osp` es la ULTIMA etapa del guardado del proyecto y
    ''' la que hace consistente el colapso de los `.osd` que hizo <c>Save_Shapedatas</c>. Va en el MISMO
    ''' lote que aquellas cuatro.</summary>
    Public Sub Save_Pack(Overwrite As Boolean,
                         Optional lote As BSA_BA2_Library_DLL.EscrituraEnElLugar.LoteConCopias = Nothing)
        If IO.File.Exists(Filename) AndAlso Overwrite = False Then Throw New Exception("OSP File already exists")
        Save_Pack_As(Me.Filename, Overwrite, lote)
    End Sub

    Public Sub Save_Pack_As(NewFilename As String, Overwrite As Boolean,
                            Optional lote As BSA_BA2_Library_DLL.EscrituraEnElLugar.LoteConCopias = Nothing)
        If IO.File.Exists(NewFilename) AndAlso Overwrite = False Then Throw New Exception("OSP File already exists")
        ' ⛔ MEDIDO: `XmlDocument.Save(String)` TIRA sobre un documento sin raíz y deja el destino
        ' intacto; `Save(Stream)` no valida nada, escribe CERO bytes y vuelve sin excepción. Un .osp que
        ' no parseó deja `xml` vacío (Reload y el constructor se comen la excepción de Load), así que sin
        ' esta guarda el guardado siguiente dejaba el proyecto del usuario en 0 bytes y reportaba éxito.
        If Me.xml.DocumentElement Is Nothing Then
            Throw New Xml.XmlException("The OSP document has no root element: refusing to write an empty project file.")
        End If
        ' Se escribe ENCIMA del .osp que ya está, con copia previa: es el proyecto del usuario y vive
        ' adentro de un mod (Data\Tools\BodySlide\SliderSets\). Misma ley que SaveNpcEspWriter (Step 7).
        BSA_BA2_Library_DLL.EscrituraEnElLugar.GuardarConCopia(NewFilename, Sub(fs) Me.xml.Save(fs), lote)
        For Each slider In Me.SliderSets
            slider.LastProjectFileSignature = slider.GetProjectFileSignature()
        Next
    End Sub




    Public ReadOnly Property IsManoloPack
        Get
            'ManoloPack="true"
            If IsNothing(xml) OrElse IsNothing(xml.DocumentElement) Then Return False
            If Not IsNothing(xml.DocumentElement.Attributes("ManoloPack")) AndAlso xml.DocumentElement.Attributes("ManoloPack").Value = "true" Then Return True
            Return False
        End Get
    End Property
    Public Shared Function Load_and_Check_Shapedata(ByRef Sliderset_Target As SliderSet_Class, verbose As Boolean) As Boolean
        Return Load_and_Check_Shapedata(Sliderset_Target, If(verbose, ProjectLoadContext.CreateInteractive(), ProjectLoadContext.CreateSilent()))
    End Function

    Public Shared Function Load_and_Check_Shapedata(ByRef Sliderset_Target As SliderSet_Class, Optional context As ProjectLoadContext = Nothing) As Boolean
        Dim currentProjectSignature As String = ""
        Dim currentShapeDataSignature As String = ""
        Dim effectiveContext = EnsureLoadContext(context)

        Try
            currentProjectSignature = Sliderset_Target.GetProjectFileSignature()

            If Sliderset_Target.LastProjectFileSignature <> "" AndAlso
           Not String.Equals(Sliderset_Target.LastProjectFileSignature, currentProjectSignature, StringComparison.Ordinal) Then

                Sliderset_Target.Unreadable_Project = False
                Sliderset_Target.Unreadable_NIF = False

                Sliderset_Target.ParentOSP.Reload(False, effectiveContext.CloneWith(analyzeCloneMaterials:=False))

                If Sliderset_Target.ParentOSP.SliderSets.Contains(Sliderset_Target) = False Then
                    Sliderset_Target.Unreadable_Project = True
                    ReportLoadIssue(effectiveContext, BuildIssueForShapeData(Sliderset_Target,
                                                                             "Project changed on disk and the selected sliderset no longer exists. Refresh the list.",
                                                                             currentProjectSignature,
                                                                             currentShapeDataSignature))
                    Return False
                End If

                currentProjectSignature = Sliderset_Target.GetProjectFileSignature()
            End If

            If Sliderset_Target.Unreadable_Project Then Return False

            currentShapeDataSignature = Sliderset_Target.GetShapeDataSignature()

            If Sliderset_Target.ShapeDataLoaded AndAlso
           String.Equals(Sliderset_Target.LastShapeDataSignature, currentShapeDataSignature, StringComparison.Ordinal) Then

                Sliderset_Target.LastShapeDataAccessUtc = Date.UtcNow
                RememberLoadedShapeDataSlot(Sliderset_Target)
                ' a load of another thread may have evicted it between the check above and the line above: then it is loaded again below
                If Sliderset_Target.ShapeDataLoaded Then Return True
            End If

            If Sliderset_Target.Unreadable_NIF AndAlso
           String.Equals(Sliderset_Target.LastShapeDataSignature, currentShapeDataSignature, StringComparison.Ordinal) Then
                Return False
            End If

            If Sliderset_Target.ShapeDataLoaded Then
                Sliderset_Target.UnloadShapeData(False)
            ElseIf Not WM_RenderExtensions.GateMutantOn("wm-merge-over-drawn") Then
                ' not loaded and still drawn: a save marks it so without emptying it (Save_Shapedatas), and the load below rewrites that same NIF
                WM_RenderExtensions.ReleaseViewsOf(Sliderset_Target)
            End If

            Sliderset_Target.Unreadable_NIF = False
            Sliderset_Target.InvalidateShapeDataLookupCache()

            Dim localOsdPaths = Sliderset_Target.OsdLocalFullPath _
            .Select(Function(pf) Correct_Path_Separator(pf)) _
            .Distinct(StringComparer.OrdinalIgnoreCase) _
            .ToArray()

            Dim externalOsdPaths = Sliderset_Target.OsdExternalFullPath _
            .Select(Function(pf) Correct_Path_Separator(pf)) _
            .Distinct(StringComparer.OrdinalIgnoreCase) _
            .ToArray()

            ' N .osd LOCALES: permitido. El canónico los soporta — SliderSet::LoadSetDiffData indexa
            ' por (archivo, bloque) y la ÚNICA diferencia entre local y externo es la carpeta donde
            ' busca (SliderSet.cpp). El gate anterior rechazaba N>=2 de plano y por eso
            ' "COR - CBBE Body Special" (CBBE Body.osd + CBBE Body Special.osd) no cargaba ni se
            ' construía, siendo el único de sus 9 proyectos que fallaba.
            '
            ' Lo que SÍ se rechaza es el mismo nombre de bloque en dos archivos: ver
            ' FindCrossFileBlockNameClash. Al cargar y no al guardar, para que el estado inconsistente
            ' no llegue a existir. Medido: 0 casos en los 3.740 sliderSets del corpus.
            If localOsdPaths.Length <> 0 Then
                Sliderset_Target.OSDContent_Local.Load(localOsdPaths)
                If localOsdPaths.Length >= 2 Then
                    Dim choque = OSD_Class.FindCrossFileBlockNameClash(Sliderset_Target.OSDContent_Local.Blocks)
                    If choque IsNot Nothing Then Throw New Exception("Block '" & choque & "' exists in more than one local osd file")
                End If
            End If
            If externalOsdPaths.Length <> 0 Then Sliderset_Target.OSDContent_External.Load(externalOsdPaths)

            ' A save leaves the project loaded no more but with its blocks (Save_Shapedatas): they are the NIF's before this load.
            Sliderset_Target.SoltarBloques()
            Sliderset_Target.NIFContent.Load_Manolo(Sliderset_Target.SourceFileFullPath)

            ' SSE: detección de física HDT-SMP. Fuente AUTORITATIVA = el NiStringExtraData in-NIF (su
            ' StringData es el path real del XML, que puede estar en cualquier carpeta de Data, p.ej.
            ' HDT\XML\); el sidecar same-basename queda como fallback. Antes solo miraba el sidecar → no
            ' detectaba mods como KS Hairdos (XML en subcarpeta) y HasPhysics daba False de más.
            If Config_App.Current.Game = Config_App.Game_Enum.Skyrim Then
                Dim sidecar = IO.Path.ChangeExtension(Sliderset_Target.SourceFileFullPath, ".xml")
                Sliderset_Target.PhysicsXmlContent = SmpPhysicsXml.ResolverXmlDeFisica(Sliderset_Target.NIFContent, sidecar, Directorios.Fallout4data)
            End If

            Sliderset_Target.ReadhighHeel()

            Sliderset_Target.ShapeDataLoaded = True
            Sliderset_Target.InvalidateShapeDataLookupCache()
            Sliderset_Target.RebuildShapeDataLookupCache()
            Sliderset_Target.SetAsideUntakenShapes()

            If Sliderset_Target.Shapes.Any(Function(pf) pf.RelatedNifShape Is Nothing) Then Throw New Exception("Shape without Nif Shapes different")
            ' ⛔ ESTE GATE NO PODÍA FALLAR. Comparaba `Count(datas CON bloques) > Count(datas)`, y el
            ' primero es un subconjunto del segundo: la desigualdad es matemáticamente imposible. O sea
            ' que el proyecto que perdía morphs en silencio (ver `OsdExternalFullPath`) pasaba por acá
            ' sin que nadie lo mirara. La comparación que sí mide es la contraria: si algún `<Data>` se
            ' quedó sin bloques, hubo un .osd que no se pudo resolver o un bloque que no está adentro.
            Dim datasDelSet = Sliderset_Target.Sliders.SelectMany(Function(pf) pf.Datas).ToList()
            Dim datasSinBloques = datasDelSet.Where(Function(pq) Not pq.RelatedOSDBlocks.Any).Count
            If datasSinBloques > 0 Then
                ' ⛔ NI TIRA NI ABRE UN CUADRO — sólo registra. Y las dos cosas están medidas:
                '
                '   • TIRAR marcaría `Unreadable_NIF` en el Catch de abajo y el proyecto dejaría de
                '     abrirse. MEDIDO sobre los 638.518 `<Data>` de los dos corpus: 169 sliderSets
                '     tienen al menos un `<Data>` cuyo bloque no está en el .osd resuelto — 108 en FO4 y
                '     61 en SSE. Perder el acceso a 169 proyectos que el usuario usa es peor que el
                '     defecto que se quería avisar.
                '   • REPORTARLO COMO ISSUE tampoco sirve: `ProcessCollectedLoadIssues` corre sobre
                '     TODOS los proyectos tras `Lee_Listbox` (Wardrobe_Manager_Form.vb:633 y :417) y con
                '     "Deep Analize" tildado eso llenaría el cuadro modal con 108 o 61 entradas en cada
                '     refresco del diccionario. Se probó y se sacó: la dosis no es usable.
                '
                ' Y no son falsos positivos: `Nezzar Collection` apunta a un `CBBE Body SMP (3BBB).osd`
                ' que no está instalado, y `UBE SE 2.0 Release TNG Addon + SMP Collision` tiene el .osd
                ' pero NINGUNO de sus 515 nombres de bloque coincide.
                '
                ' ⚠️ PENDIENTE: surfacearlo bien es una decisión de UI que no está tomada — una marca por
                ' proyecto en la lista, o una sección aparte del reporte, NO un modal que enumera 169.
                ' El gate viejo comparaba `Count(datas con bloques) > Count(datas)`, que es imposible:
                ' el problema nunca se vio porque nunca pudo dispararse.
                ' ⛔ VB no deja capturar un parametro `ByRef` en un lambda (BC36639): se copia a un
                ' local primero, que es lo que hace el resto del repo con `LogLazy`.
                Dim nomSet = Sliderset_Target.Nombre
                Dim nSin = datasSinBloques, nTot = datasDelSet.Count
                Logger.LogLazy(Function() $"[OSD-SIN-BLOQUES] {nomSet}: " &
                                          $"{nSin} de {nTot} <Data> sin bloque en el .osd resuelto")
            End If
            If Sliderset_Target.Sliders.SelectMany(Function(pf) pf.Datas).Select(Function(pf) (pf.Nombre.ToLower + pf.ParentSlider.Nombre.ToLower)).GroupBy(Function(key) key).Any(Function(g) g.Count() > 1) Then Throw New Exception("Duplicated Slider Data")

            Sliderset_Target.LastProjectFileSignature = currentProjectSignature
            Sliderset_Target.LastShapeDataSignature = currentShapeDataSignature
            Sliderset_Target.LastShapeDataAccessUtc = Date.UtcNow

            RememberLoadedShapeDataSlot(Sliderset_Target)

            If effectiveContext.AnalyzeCloneMaterials AndAlso
           Not IsNothing(Sliderset_Target.ParentOSP) AndAlso
           Sliderset_Target.ParentOSP.IsManoloPack Then
                ReportLoadIssue(effectiveContext, Clone_Materials_class.BuildCloneMaterialMissingOriginalIssue(Sliderset_Target))
                ReportLoadIssue(effectiveContext, Clone_Materials_class.BuildCloneMaterialPendingIssue(Sliderset_Target))
            End If

        Catch ex As Exception
            Sliderset_Target.UnloadShapeData(False)
            Sliderset_Target.ShapeDataLoaded = False
            If Sliderset_Target.Unreadable_Project = False Then
                Sliderset_Target.Unreadable_NIF = True
            End If
            Sliderset_Target.LastProjectFileSignature = currentProjectSignature
            Sliderset_Target.LastShapeDataSignature = currentShapeDataSignature
            ReportLoadIssue(effectiveContext, BuildIssueForShapeData(Sliderset_Target, ex.Message, currentProjectSignature, currentShapeDataSignature))
            Return False
        End Try

        Return True
    End Function

    Public Shared Function Load_and_CHeck_Project(ByRef Sliderset_Target As SliderSet_Class, Optional context As ProjectLoadContext = Nothing) As Boolean
        Dim nombre As String = "(No Name)"
        If Sliderset_Target.Unreadable_Project Then Return False

        Dim effectiveContext = EnsureLoadContext(context)

        Try
            Dim Sset = Sliderset_Target.Nodo

            If Sset.Attributes("name").Value = "" Then Throw New Exception("No name") Else nombre = Sset.Attributes("name").Value
            If Sset.SelectNodes("DataFolder").Count <> 1 Then Throw New Exception("Datafolder not found or more than one")
            If Sset.SelectNodes("SourceFile").Count <> 1 Then Throw New Exception("SourceFile not found or more than one")
            If Sset.SelectNodes("OutputPath").Count <> 1 Then Throw New Exception("OutputPath not found or more than one")
            If Sset.SelectNodes("OutputFile").Count <> 1 Then Throw New Exception("OutputFile not found or more than one")
            If Sset.SelectNodes("Shape").Count < 1 Then Throw New Exception("No Shapes")
        Catch ex As Exception
            Sliderset_Target.Unreadable_Project = True
            ReportLoadIssue(effectiveContext, BuildIssueForProjectValidation(Sliderset_Target, nombre, ex.Message))
            Return False
        End Try

        Return True
    End Function

    Public Sub Lee_Slidersets(Deep_Analize As Boolean, Optional context As ProjectLoadContext = Nothing, Optional onSliderProcessed As Action = Nothing)
        Dim effectiveContext = EnsureLoadContext(context)
        SliderSets.Clear()
        Try
            For Each Sset As XmlNode In xml.DocumentElement.SelectNodes("SliderSet")
                Dim Sliderset_target As SliderSet_Class
                Sliderset_target = YaEstan.FirstOrDefault(Function(pf) pf.Nombre.Equals(Sset.Attributes("name").Value, StringComparison.OrdinalIgnoreCase))
                If Not IsNothing(Sliderset_target) Then
                    Sliderset_target.Reload(Sset)
                Else
                    Sliderset_target = New SliderSet_Class(Sset, Me)
                End If
                Dim projectLoaded = Load_and_CHeck_Project(Sliderset_target, effectiveContext)
                If Deep_Analize AndAlso projectLoaded Then Load_and_Check_Shapedata(Sliderset_target, effectiveContext.CloneWith(analyzeCloneMaterials:=effectiveContext.AnalyzeCloneMaterials))
                SliderSets.Add(Sliderset_target)
                If onSliderProcessed IsNot Nothing Then
                    Try
                        onSliderProcessed.Invoke()
                    Catch
                    End Try
                End If
            Next

        Catch ex As Exception
            ReportLoadIssue(effectiveContext, BuildIssueForOspRead(Me.Filename, "Error processing OSP file. " & ex.Message))
        End Try
    End Sub

    Private Function Check_repeated(Nombre As String) As Boolean
        If SliderSets.Any(Function(pf) pf.Nombre.Equals(Nombre, StringComparison.OrdinalIgnoreCase)) Then
            MsgBox("Project name already exists, it will not be processed", vbCritical, "Duplicated")
            Return False
        End If
        Return True
    End Function
    Public Function Agrega_Proyecto(Sliderset_Source As SliderSet_Class, Nombre_Proyecto As String, Filename As String, ExcludeReference As Boolean, OverwriteShapeFiles As Boolean, Keep_Physics As Boolean, ChangeOutputDir As Boolean, Optional context As ProjectLoadContext = Nothing) As SliderSet_Class
        If Check_repeated(Nombre_Proyecto) = False Then Return Nothing
        ' Add project and update
        Dim Sliderset_Target As SliderSet_Class = AddProject(Sliderset_Source, context)
        If IsNothing(Sliderset_Target) Then Return Nothing
        If ChangeOutputDir AndAlso Sliderset_Target.OutputPathValue.Contains("ManoloCloned") = False Then
            If Sliderset_Target.OutputPathValue.Correct_Path_Separator.StartsWith("meshes\", StringComparison.OrdinalIgnoreCase) Then
                Sliderset_Target.OutputPathValue = String.Concat("meshes\ManoloCloned\", Sliderset_Target.OutputPathValue.Correct_Path_Separator.AsSpan("meshes\".Length))
            Else
                Sliderset_Target.OutputPathValue = "meshes\ManoloCloned\" + Sliderset_Target.OutputPathValue.Correct_Path_Separator
            End If
        End If


        Dim Old_Nif = IO.Path.Combine(IO.Path.Combine(Directorios.ShapedataRoot, Sliderset_Source.DataFolderValue), Sliderset_Source.SourceFileValue)
        Dim Old_Osd = Old_Nif.Replace(".nif", ".osd", StringComparison.OrdinalIgnoreCase)

        ' Procesa los cambios de nombre
        ' ⛔ SI NO RENOMBRO, NO SE SIGUE. Sin esto el target queda apuntando al DataFolder/SourceFile del
        ' ORIGEN y el Save_Shapedatas de abajo pisa los archivos del proyecto fuente con el clon mutado.
        If Not Sliderset_Target.Update_Names(Nombre_Proyecto, Me.Nombre, context) Then
            SliderSets.Remove(Sliderset_Target)
            If Not IsNothing(Sliderset_Target.Nodo) AndAlso Not IsNothing(Sliderset_Target.Nodo.ParentNode) Then
                Sliderset_Target.Nodo.ParentNode.RemoveChild(Sliderset_Target.Nodo)
            End If
            ' ⛔ Y del LRU estatico tambien. `Load_and_Check_Shapedata` lo anoto en `LoadedShapeDataSlots`;
            ' con `Default_Memory_Pause = True` (batch, Merge) no hay eviccion, asi que cada rechazado
            ' de la tanda quedaba retenido con su NIF y su OSD.
            OSP_Project_Class.ForgetLoadedShapeDataSlot(Sliderset_Target)
            Return Nothing
        End If

        ' Define High Heels. Se propaga el valor EFECTIVO y su condición de autorizado: el clon nace
        ' con su propio sidecar (Save_Shapedatas más abajo), así que si el origen tenía intención el
        ' destino la hereda como intención y no vuelve a depender de la autodetección.
        Sliderset_Target.HighHeelHeight = Sliderset_Source.HighHeelHeight
        Sliderset_Target.HighHeelAuthored = Sliderset_Source.HighHeelAuthored

        ' Exclude reference
        If ExcludeReference = True Then
            Dim refShape = Sliderset_Target.Shapes.FirstOrDefault(Function(pf) pf.IsReference)
            If refShape IsNot Nothing Then Sliderset_Target.RemoveShape(refShape)
        End If

        ' Saca Physics — BSClothExtraData applies to both FO4 and SSE; sidecar XML is SSE HDT-SMP only
        If Not Keep_Physics Then
            Sliderset_Target.NIFContent.RemoveBlocksOfType(Of BSClothExtraData)()
            Sliderset_Target.PhysicsXmlContent = Nothing
        End If

        ' Make Local Sliders
        Make_Sliders_Local(Sliderset_Target)
        Sliderset_Target.InvalidateAllLookupCaches()
        ' ⛔⛔ SI EL USUARIO DIJO "NO", NO SE GRABA EL .osp NI SE DEVUELVE UN PROYECTO.
        ' `Save_Shapedatas` era un `Sub`: el "no reemplaces" era INDISTINGUIBLE de un guardado exitoso.
        ' Con eso, `Rename_Clone_Target` veía un resultado no-Nothing y ejecutaba `RemoveProject(original)`,
        ' que BORRA del disco el .nif/.osd/.hht del proyecto ORIGINAL — el usuario decía "no pises nada" y
        ' perdía el original. Antes había una red por accidente (con un .hht existente `SaveHighHeel` tiraba
        ' y abortaba la cadena); al unificar la pregunta esa red desapareció, así que la señal tiene que ser
        ' explícita.
        ' ⛔⛔ EL UNDO TAMBIEN CUANDO `Save_Shapedatas` TIRA, no solo cuando devuelve False. El bloque de
        ' limpieza de abajo colgaba UNICAMENTE del `If Not ... Then`, y este metodo no tiene un solo `Try`:
        ' si la escritura de la shapedata sube una EXCEPCION —`GuardarConCopia` sin respaldo posible es el
        ' disparador medido: destino tomado, disco lleno, permisos— el undo se salteaba entero y el
        ' PROYECTO FANTASMA quedaba en el DOM y en `SliderSets`. El daño no se queda ahi: el item SIGUIENTE
        ' del lote llama `Save_Pack_As`, que serializa el DOM CON el fantasma, y el `.osp` termina
        ' declarando un proyecto cuyo `.nif` nunca se escribio ⇒ `Unreadable_NIF` para siempre. Y el cartel
        ' del lote MIENTE: dice "left in place" sobre un proyecto que si se toco.
        ' El `Throw` se conserva —el llamador tiene que enterarse— pero el DOM vuelve limpio primero.
        ' El lote abarca las CINCO etapas: las cuatro de `Save_Shapedatas` y el `.osp` del `Save_Pack_As`
        ' de mas abajo, que es el que hace consistente el colapso de los `.osd`. Nace acá por eso.
        Dim escrito As Boolean
        Dim lote = BSA_BA2_Library_DLL.EscrituraEnElLugar.NuevoLote()
        Try
            Try
                escrito = Sliderset_Target.Save_Shapedatas(OverwriteShapeFiles, lote)
            Catch
                DeshacerProyectoFantasma(Sliderset_Target)
                Throw
            End Try

        If Not escrito Then
            ' ⛔⛔ DESHACER EL AddProject. Cortar acá sin limpiar dejaba un PROYECTO FANTASMA: `AddProject`
            ' ya hizo `xml.DocumentElement.AppendChild(...)` Y `SliderSets.Add(...)`, y sólo limpia cuando
            ' falla ÉL. El fantasma aparecía en la lista (`Lee_Listbox_Targets` corre FUERA del chequeo de
            ' Nothing) y, si el usuario lo borraba, `RemoveProject` → `Remove_DataShapeFiles` borraba
            ' EXACTAMENTE los .nif/.osd/.hht que el usuario acababa de negarse a pisar, porque
            ' `Update_Names` ya había apuntado el target a esos nombres. Y cualquier `Save_Pack_As`
            ' posterior serializaba el DOM con el fantasma adentro.
            ' ⛔ NO se usa `RemoveProject`: ese BORRA ARCHIVOS DEL DISCO, que es justo lo que hay que evitar.
            ' Esto es la misma limpieza quirúrgica que hace `AddProject` en su propio camino de fallo.
            DeshacerProyectoFantasma(Sliderset_Target)
            Return Nothing
        End If

            ' Graba el proyecto — ULTIMA etapa del lote.
            Save_Pack_As(Filename, True, lote)
            lote.Confirmar()
        Finally
            lote.Dispose()
        End Try
        Return Sliderset_Target
    End Function

    ''' <summary>Deshace el <c>AddProject</c> de un target que no llego a escribir su shapedata.
    ''' <para>⛔ UNA SOLA LIMPIEZA, DOS CAMINOS DE FALLO. `AddProject` ya hizo `AppendChild` Y
    ''' `SliderSets.Add`, y solo limpia cuando falla EL. Si el target no se escribe —porque el usuario dijo
    ''' que no (False) o porque la escritura TIRO— hay que sacarlo de los tres lugares donde quedo anotado.
    ''' Esto vivia inline en la rama del False; el camino de la excepcion no lo tenia, y esa es exactamente
    ''' la diferencia que dejaba el PROYECTO FANTASMA en el DOM.</para>
    ''' <para>⛔ NO se usa `RemoveProject`: ese BORRA ARCHIVOS DEL DISCO, que es justo lo que hay que
    ''' evitar — el usuario acaba de negarse a pisarlos, o no se pudieron escribir.</para></summary>
    Private Sub DeshacerProyectoFantasma(Sliderset_Target As SliderSet_Class)
        If Sliderset_Target Is Nothing Then Return
        ' De instancia y `SliderSets` a secas: es la MISMA coleccion que tocaba el bloque inline
        ' (`Me.SliderSets`), la del OSP al que `AddProject` acaba de agregarlo.
        SliderSets.Remove(Sliderset_Target)
        If Not IsNothing(Sliderset_Target.Nodo) AndAlso Not IsNothing(Sliderset_Target.Nodo.ParentNode) Then
            Sliderset_Target.Nodo.ParentNode.RemoveChild(Sliderset_Target.Nodo)
        End If
        ' ⛔ Y del LRU estatico tambien. `Load_and_Check_Shapedata` lo anoto en `LoadedShapeDataSlots`;
        ' con `Default_Memory_Pause = True` (batch, Merge) no hay eviccion, asi que cada rechazado
        ' de la tanda quedaba retenido con su NIF y su OSD.
        OSP_Project_Class.ForgetLoadedShapeDataSlot(Sliderset_Target)
    End Sub

    ''' <summary>Nombre para una shape de <paramref name="target"/> que entra a <paramref name="madre"/>: el actual si
    ''' no choca, si no <c>nombre_0</c>, <c>nombre_1</c>... (el esquema de Check_Unique_Shapename) hasta que quede libre por
    ''' la ley única de nombres de forma (SliderSet_Class.ShapeNameFree, ola 7g) en la madre Y en target sin la propia: el
    ''' resultado lleva las shapes de los dos .osp (tomadas y apartadas: r19k-04 lleva las apartadas) y los bloques de los dos
    ''' NIF (Merge_Shapes_Original copia todos los de target, también los que su .osp no lista).</summary>
    Private Shared Function NombreUnicoParaMerge(madre As SliderSet_Class, target As SliderSet_Class, propia As Shape_class) As String
        Dim base = propia.Nombre
        Dim choca = Function(n As String) Not madre.ShapeNameFree(n) OrElse Not target.ShapeNameFree(n, propia)
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 14): the madre side only (the target's other shapes and its NIF left out).
        If WM_RenderExtensions.GateMutantOn("g7-merge-no-target-side") Then choca = Function(n As String) Not madre.ShapeNameFree(n)
#End If
        Return If(choca(base), SliderSet_Class.PrimerNombreLibre(base, 0, Function(n) Not choca(n)), base)
    End Function

    Public Shared Function Merge_Proyecto(Sliderset_Madre As SliderSet_Class, Sliderset_Source As SliderSet_Class, ExcludeReference As Boolean, Keep_Physics As Boolean, Optional context As ProjectLoadContext = Nothing) As SliderSet_Class
        ' Add project and update
        Dim Sliderset_Target = New SliderSet_Class(Sliderset_Madre.ParentOSP.xml.ImportNode(Sliderset_Source.Nodo.Clone, True), Sliderset_Madre.ParentOSP)
        Dim loadContext = If(context, ProjectLoadContext.CreateInteractive())
        If OSP_Project_Class.Load_and_CHeck_Project(Sliderset_Target, loadContext) = False OrElse OSP_Project_Class.Load_and_Check_Shapedata(Sliderset_Target, loadContext) = False Then
            ' ⛔ ERA EL UNICO Return de este metodo que no soltaba el slot. `Load_and_Check_Shapedata`
            ' anota el target en `LoadedShapeDataSlots` ANTES de poder fallar (su Catch cubre el tramo de
            ' ReportLoadIssue/BuildCloneMaterialIssue), asi que con Default_Memory_Pause=True el cascaron
            ' quedaba retenido para siempre. `Forget` es Remove bajo lock: no-op si nunca se anoto —el
            ' caso en que el OrElse corta en Load_and_CHeck_Project— y no descarga nada, asi que no le
            ' puede sacar datos a nadie. El Catch de Load_and_Check_Shapedata ya hizo UnloadShapeData.
            OSP_Project_Class.ForgetLoadedShapeDataSlot(Sliderset_Target)
            Return Nothing
        End If

        ' ⛔⛔ LA INSTANTANEA VA ACA: EN EL BORDE, ANTES DE LA PRIMERA MUTACION DE LA MADRE. Todo lo que
        ' sigue la toca —tacones, sliders, shapes, datas, bloques OSD, la geometria del NIF y los datas que
        ' `Make_Sliders_Local` vuelve locales— y el guardado recien ocurre al final. Una sola puerta en el
        ' borde, nunca un undo por item: ver `SliderSet_Class.TomarInstantanea` para el costo medido y para
        ' por que el NIF no entra en la instantanea.
        Dim instantaneaMadre = Sliderset_Madre.TomarInstantanea()
        ' the views that draw the destination drop their meshes first: the merge adds the source's blocks to the NIF they read
        If Not WM_RenderExtensions.GateMutantOn("wm-merge-over-drawn") Then WM_RenderExtensions.ReleaseViewsOf(Sliderset_Madre)
        Dim mergeConfirmado As Boolean = False
        ' ⛔ EL CUERPO ENTERO VA ADENTRO DEL Try. No se re-indentó a propósito: el diff tiene que dejar ver
        ' que lo único que cambió es la puerta, no 150 líneas movidas.
        Try

        ' Define HighHeels. El source ya trae su valor resuelto por el sidecar canónico (antes el clon
        ' se construía reparentado al pack DESTINO y su sidecar se buscaba en la carpeta equivocada,
        ' así que el merge no transfería los tacones). Decidir aquí es INTENCIÓN: se marca autorizado.
        Dim avisarTaconesDistintos As Boolean = False
        If Sliderset_Target.HighHeelHeight <> 0 Then
            If Sliderset_Madre.IsHighHeel = False OrElse Sliderset_Madre.HighHeelHeight = Sliderset_Target.HighHeelHeight Then
                Sliderset_Madre.HighHeelHeight = Sliderset_Target.HighHeelHeight
            Else
                Sliderset_Madre.HighHeelHeight = Math.Max(Sliderset_Madre.HighHeelHeight, Sliderset_Target.HighHeelHeight)
                ' ⛔ El aviso se DIFIERE hasta pasado el punto de no retorno: acá el merge todavia puede
                ' rechazarse mas abajo, y avisarle al usuario "Higher assumed" de algo que despues se
                ' descarta —y que ademas se revierte en el undo— es informacion falsa.
                avisarTaconesDistintos = True
            End If
            Sliderset_Madre.HighHeelAuthored = True
        End If

        Dim Old_Nif = IO.Path.Combine(IO.Path.Combine(Directorios.ShapedataRoot, Sliderset_Target.DataFolderValue), Sliderset_Target.SourceFileValue)
        Dim Old_Osd = Old_Nif.Replace(".nif", ".osd", StringComparison.OrdinalIgnoreCase)

        ' Procesa los cambios de nombre
        ' Mismo motivo que en Agrega_Proyecto: sin renombrar, lo de abajo escribe sobre el origen.
        ' ⛔ ACA VIVIA UN UNDO DIRIGIDO —devolvia a mano `HighHeelHeight` y `HighHeelAuthored`— y lo
        ' reemplaza la instantanea del borde. Ese undo era correcto para lo unico que existia cuando se
        ' escribio, y por eso mismo es el ejemplo del patron que no se repite: cubria los tacones y ninguna
        ' de las otras seis clases de mutacion, asi que TODOS los Return de mas abajo salian sin deshacer
        ' nada. Deshacer por item obliga a acordarse; la puerta del borde no.
        If Not Sliderset_Target.Update_Names(Sliderset_Madre.Nombre, Sliderset_Madre.ParentOSP.Nombre, context) Then
            OSP_Project_Class.ForgetLoadedShapeDataSlot(Sliderset_Target)
            Return Nothing
        End If

        ' Agrega Sliders Faltantes
        For Each slid In Sliderset_Target.Sliders
            If Sliderset_Madre.SliderConNombre(slid.Nombre) Is Nothing Then
                Dim nodo = Sliderset_Madre.Nodo.AppendChild(Sliderset_Madre.ParentOSP.xml.ImportNode(slid.Nodo.Clone, True))
                For Each ch In nodo.SelectNodes("Data")
                    nodo.RemoveChild(ch)
                Next
                Dim new_slider As New Slider_class(nodo, Sliderset_Madre)
                Sliderset_Madre.Sliders.Add(new_slider)
                Sliderset_Madre.NotifySlidersChanged()
            End If
        Next
        Sliderset_Target.InvalidateAllLookupCaches()

        ' Exclude reference for the source
        If ExcludeReference = True Then
            Dim refShapeSource = Sliderset_Target.Shapes.FirstOrDefault(Function(pf) pf.IsReference)
            If refShapeSource IsNot Nothing Then Sliderset_Target.RemoveShape(refShapeSource)
        End If

        ' Reference
        If Sliderset_Madre.Shapes.Any(Function(pf) pf.IsReference) Then
            For Each extsh In Sliderset_Target.Shapes.Where(Function(pf) pf.IsReference)
                For Each dat In extsh.Related_Slider_data.ToList
                    If dat.Islocal = False Then
                        For Each block In dat.RelatedOSDBlocks.ToList
                            Sliderset_Target.OSDContent_Local.Clone_block(block)
                        Next
                    End If
                    dat.Islocal = True
                    ' El .osd de la MADRE, que es la única que se guarda (Save_Shapedatas más abajo).
                    ' Era `Sliderset_Madre.OsdLocalFullPath.First`: con más de un .osd local eso
                    ' devuelve el PRIMERO en orden de documento, que no tiene por qué ser el del
                    ' proyecto — medido en COR - CBBE Body Special devuelve "CBBE Body.osd" y no
                    ' "CBBE Body Special.osd". Los bloques terminaban escritos en un archivo y los
                    ' <Data> apuntando a otro.
                    dat.TargetOsd = Sliderset_Madre.LocalOsdFileName
                Next
                extsh.Datafolder = ClearReferenceStringArray.ToList
            Next
        End If

        ' Procesa Merge
        ' Ola 7g (r19k-04, decision del usuario: LLEVARLA AL RESULTADO): las formas APARTADAS del proyecto que se suma
        ' (UntakenShapes: particulas, agua, cielo de FO4) entran igual que las tomadas - su nodo <Shape>, sus datos y, por
        ' Merge_Shapes_Original de abajo, su bloque del NIF -, porque el juego si las dibuja. En la madre quedan apartadas
        ' (SetAsideUntakenShapes despues de fusionar los NIF): no se dibujan, el aviso del cuadro las nombra y un guardado las
        ' conserva. El renombre por choque las cubre: RenombrarIdentidad renombra el bloque de una apartada (NifBlocksOf).
        Dim subind As Integer = 0
        For Each Shap In Sliderset_Target.ShapesInOspOrder()
#If DEBUG Then
            ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 1): HEAD's merge - the taken shapes only.
            If WM_RenderExtensions.GateMutantOn("g7-merge-taken-only") AndAlso Sliderset_Target.UntakenShapes.Contains(Shap) Then Continue For
#End If

            ' Primero cambia el nombre. Único sobre Madre (que ya tiene, con su nombre nuevo, las shapes de Target ya
            ' procesadas) ∪ las demás shapes de Target, con los nombres ACTUALES: antes era solo sobre Madre y, si el
            ' nombre nuevo chocaba con otra shape de Target, la búsqueda por nombre de la shape del NIF agarraba la
            ' equivocada.
            Dim nombre_Viejo As String = Shap.Nombre
            Dim nombre_Nuevo As String = NombreUnicoParaMerge(Sliderset_Madre, Sliderset_Target, Shap)

            If nombre_Viejo <> nombre_Nuevo Then
                ' Datos: ley PROPIA de Merge (los bloques se renombran contra el destino más abajo); aquí solo el target.
                ' La lista se toma antes de la identidad: Related_Slider_data resuelve por el target actual.
                For Each dat In Shap.Related_Slider_data.ToList
                    dat.Target = nombre_Nuevo
                Next
                ' Identidad: NIF + animación + palette, <Shape>, material, SMP, ReferenceInfo (sede única con Rename).
                Dim ident = ShapeRenameHelper.RenombrarIdentidad(Shap, Sliderset_Target, nombre_Nuevo)
                If ident.SmpNoParseable Then
                    ReportLoadIssue(loadContext, New ProjectLoadIssue With {
                        .Kind = ProjectLoadIssueKind.PhysicsXmlNotRenamed,
                        .OspFile = If(Sliderset_Target.ParentOSP?.Filename, ""),
                        .ProjectName = Sliderset_Target.Nombre,
                        .Message = $"shape '{nombre_Viejo}' was renamed to '{nombre_Nuevo}' but the physics XML could not be parsed; its physics still refer to the old name.",
                        .ShapeNames = New List(Of String) From {nombre_Viejo, nombre_Nuevo}})
                End If
            End If

            ' Agrega shape
            Dim pointer As XmlNode = Sliderset_Madre.Nodo.SelectNodes("Shape").Item(Sliderset_Madre.Nodo.SelectNodes("Shape").Count - 1)
            Dim new_Shape As New Shape_class(Sliderset_Madre.Nodo.InsertAfter(Sliderset_Madre.ParentOSP.xml.ImportNode(Shap.Nodo.Clone, True), pointer), Sliderset_Madre)
            Sliderset_Madre.Shapes.Add(new_Shape)
            Sliderset_Madre.InvalidateAllLookupCaches()

            ' Agrega dat
            For Each dat In Shap.Related_Slider_data.ToList
                ' Primero cambia el nombre. ⛔ SOLO de los datos LOCALES (sus bloques viajan al .osd de la madre). Un dato
                ' EXTERNO apunta por nombre a un bloque de un .osd ajeno que no se renombra: cambiarle el name lo dejaba
                ' sin bloque (el morph se perdia al guardar; es el defecto [01] de OutfitProject::RenameShape). BodySlide
                ' carga el bloque externo por su name y lo aplica por target (SliderSet.cpp:381): basta el target nuevo.
                If dat.Islocal Then
                    Dim dat_Viejo As String = dat.TargetSlider
                    Dim dat_Nuevo As String = Sliderset_Madre.Check_Unique_DataName(dat.Target.Replace(":", "_"), dat.ParentSlider.Nombre)
                    If dat_Nuevo <> dat_Viejo Then
                        For Each osd In dat.RelatedLocalOSDBlocks.ToList
                            osd.BlockName = dat_Nuevo
                        Next
                        dat.TargetSlider = dat_Nuevo
                        dat.Nombre = dat_Nuevo
                        Sliderset_Target.InvalidateAllLookupCaches()
                    End If

                    For Each block In dat.RelatedLocalOSDBlocks
                        If Not Sliderset_Madre.OSDContent_Local.Blocks.Any(Function(pf) pf.BlockName.Equals(dat_Nuevo, StringComparison.OrdinalIgnoreCase)) Then
                            Sliderset_Madre.OSDContent_Local.Clone_block(block)
                        End If
                    Next
                Else
                    ' Externo cuyo name YA lo usa un dato de la madre (en CUALQUIER slider: BodySlide indexa el nombre por
                    ' archivo y en todo el set, osdNames[archivo][dataName] SliderSet.cpp:381 / namedSet DiffData.cpp:285-290,
                    ' y el ultimo pisa el target; en la app, mismo slider = "Duplicated Slider Data"). Renombrarlo lo deja sin
                    ' bloque. Se MATERIALIZA: sus diffs se copian al .osd local de la madre con un nombre unico (name, texto y
                    ' BlockName juntos), como Merge ya hace con las referencias. Sin choque conserva su nombre y queda externo.
                    ' Decision del usuario 3-oct-2026 ("copiar solo si choca").
                    Dim nombreExterno = dat.Nombre
                    If Sliderset_Madre.Sliders.SelectMany(Function(pf) pf.Datas).Any(Function(d) d.Nombre.Equals(nombreExterno, StringComparison.OrdinalIgnoreCase)) Then
                        Dim nombreUnico = Sliderset_Madre.Check_Unique_DataName(dat.Target.Replace(":", "_"), dat.ParentSlider.Nombre)
                        For Each block In dat.RelatedExternalOSDBlocks.ToList
                            Dim copia As New OSD_Block_Class(Sliderset_Madre.OSDContent_Local) With {.BlockName = nombreUnico}
                            copia.DataDiff.AddRange(block.SnapshotDiffs())
                            copia.RebuildCompactArrays()
                            Sliderset_Madre.OSDContent_Local.Blocks.Add(copia)
                        Next
                        dat.Islocal = True
                        dat.TargetOsd = Sliderset_Madre.LocalOsdFileName
                        dat.Nombre = nombreUnico
                        dat.TargetSlider = nombreUnico
                        Sliderset_Target.InvalidateAllLookupCaches()
                    End If
                End If

                Dim slid As Slider_class = Sliderset_Madre.SliderConNombre(dat.ParentSlider.Nombre)
                If slid Is Nothing Then Continue For
                Dim new_dat As New Slider_Data_class(slid.Nodo.AppendChild(Sliderset_Madre.ParentOSP.xml.ImportNode(dat.Nodo.Clone, True)), slid)
                slid.Datas.Add(new_dat)
                Sliderset_Madre.InvalidateAllLookupCaches()
            Next

        Next

        ' Merge Shapes
        Nifcontent_Class_Manolo.Merge_Shapes_Original(Sliderset_Madre.NIFContent, Sliderset_Target.NIFContent, Keep_Physics)
        ' Ola 7g (r19k-04): con los bloques ya en el NIF de la madre, las formas que el cargador no toma vuelven a UntakenShapes
        ' (la misma ley que al cargar: no se editan, no se dibujan, se guardan).
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 1): the merged madre not split again (its set-aside shapes left in Shapes).
        If Not WM_RenderExtensions.GateMutantOn("g7-no-setaside-after-merge") Then Sliderset_Madre.SetAsideUntakenShapes()
#Else
        Sliderset_Madre.SetAsideUntakenShapes()
#End If
        Sliderset_Madre.InvalidateAllLookupCaches()

        ' SSE: merge HDT-SMP XML physics (take first, same behaviour as FO4 BSClothExtraData)
        If Config_App.Current.Game = Config_App.Game_Enum.Skyrim AndAlso Keep_Physics Then
            If String.IsNullOrEmpty(Sliderset_Madre.PhysicsXmlContent) Then
                Sliderset_Madre.PhysicsXmlContent = Sliderset_Target.PhysicsXmlContent
            ElseIf Not String.IsNullOrEmpty(Sliderset_Target.PhysicsXmlContent) Then
                MsgBox("The destination mesh already has physics. Physics from the merged mesh will be omitted.", vbInformation, "Merge Physics")
            End If
        End If

        ' Make Local Sliders
        Make_Sliders_Local(Sliderset_Madre)

        ' ⛔ El clon ya cumplio su funcion: sus shapes, sliders y bloques OSD se copiaron a la madre
        ' (`CloneShape_Original`/`Clone_block` clonan, no comparten), y su Nodo es un huerfano que nunca se
        ' appendeo. Pero `Load_and_Check_Shapedata` lo anoto en el LRU estatico y nadie lo saca: con
        ' `Default_Memory_Pause = True` (batch) cada source mergeado quedaba retenido con su NIF y su OSD.
        ' Va ANTES del guardado a proposito: si el guardado falla y sale por Return, el olvido ya ocurrio.
        OSP_Project_Class.ForgetLoadedShapeDataSlot(Sliderset_Target)

        ' Graba OSD y NIF
        ' ⚠️ Nothing = "no muevas el source a Processed" y el disco queda intacto (ni .osd, ni .nif, ni .osp
        ' se escribieron: el Return False de Save_Shapedatas esta antes del Save_As_Manolo del NIF). Lo que
        ' NO se deshace es la madre EN MEMORIA: a esta altura ya tiene los shapes, los sliders, los bloques
        ' OSD y la geometria del source, sin rollback. Si el siguiente item del bucle guarda, commitea
        ' tambien este merge.
        ' El lote abarca las cinco etapas: las cuatro de `Save_Shapedatas` y el `.osp` del
        ' `Save_Pack_As` de abajo. Nace acá porque el `.osp` se escribe en OTRO metodo.
        Dim lote = BSA_BA2_Library_DLL.EscrituraEnElLugar.NuevoLote()
        Try
            If Not Sliderset_Madre.Save_Shapedatas(True, lote) Then Return Nothing

        ' Graba el proyecto
            Sliderset_Madre.ParentOSP.Save_Pack_As(Sliderset_Madre.ParentOSP.Filename, True, lote)
            lote.Confirmar()
            ' ⛔ EL PUNTO DE NO RETORNO, Y VA ACA ADENTRO. Recien con el lote confirmado el merge esta en
            ' disco; a partir de este instante el `Finally` de afuera NO tiene que revertir la memoria.
            mergeConfirmado = True
        Finally
            lote.Dispose()
        End Try

        ' ⛔ EL AVISO DE TACONES SE MUESTRA ACÁ, NO DONDE SE DECIDE. Se decide arriba (donde se toma la
        ' altura más alta) pero se DIFIERE hasta este punto porque hasta acá el merge todavía se puede
        ' rechazar: el gate de `Update_Names` y el `Save_Shapedatas` de recién devuelven Nothing, y en
        ' esos casos el usuario veía "Higher assumed" por un merge que NUNCA ocurrió.
        ' ⛔ Y VA DESPUÉS DE `Save_Pack_As`, no antes: `Save_Pack_As` no rechaza pero PUEDE TIRAR
        ' (`xml.Save`). Éste es el único punto del método donde ya no queda nada que pueda fallar.
        If avisarTaconesDistintos Then MsgBox("Different High Heels setup. Higher assumed", vbInformation, "Warning")

        Return Sliderset_Madre
        Finally
            ' ⛔ SE RESTAURA POR TODAS LAS SALIDAS QUE NO CONFIRMARON: los `Return Nothing` de arriba y
            ' cualquier excepcion. El orden con el lote es el que importa y ya ocurrio: el `Dispose` del
            ' lote (adentro, mas arriba) devolvio el DISCO al estado previo, y recien entonces esto
            ' devuelve la MEMORIA leyendo de ese disco. `RestaurarDesde` no tira, asi que la excepcion
            ' ORIGINAL sube intacta — la causa nunca la pisa el rollback.
#If DEBUG Then
            ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 5): no rollback of the madre in memory.
            If Not mergeConfirmado AndAlso Not WM_RenderExtensions.GateMutantOn("g7-no-restore") Then Sliderset_Madre.RestaurarDesde(instantaneaMadre)
#Else
            If Not mergeConfirmado Then Sliderset_Madre.RestaurarDesde(instantaneaMadre)
#End If
        End Try
    End Function

    Private Shared Sub Make_Sliders_Local(Sliderset_Target As SliderSet_Class, Optional KeepSafeReferences As Boolean = True)
        For Each extsh In Sliderset_Target.ShapesInOspOrder().Where(Function(pf) pf.IsExternal)
#If DEBUG Then
            ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 6): HEAD's walk - the taken shapes only.
            If WM_RenderExtensions.GateMutantOn("g7-local-taken-only") AndAlso Sliderset_Target.UntakenShapes.Contains(extsh) Then Continue For
#End If
            If extsh.IsSafeReference = False OrElse KeepSafeReferences = False Then
                For Each dat In extsh.Related_Slider_data.ToList
                    If dat.Islocal = False Then
                        For Each block In dat.RelatedOSDBlocks.ToList
                            Sliderset_Target.OSDContent_Local.Clone_block(block)
                        Next
                    End If
                    dat.Islocal = True
                    ' Sliderset_Target acá es SIEMPRE el sliderset que se va a guardar (Agrega_Proyecto
                    ' le pasa el destino, Merge_Proyecto le pasa la madre), así que su .osd canónico es
                    ' el destino real de los bloques. Era `OsdLocalFullPath.First`, que además se
                    ' evaluaba DESPUÉS de poner Islocal=True: el propio Data recién volteado ya entraba
                    ' en esa colección con su TargetOsd EXTERNO todavía puesto, y podía ser el que
                    ' `.First` devolvía.
                    dat.TargetOsd = Sliderset_Target.LocalOsdFileName
                Next
                extsh.Datafolder = OldReferenceStringArray.ToList
            End If
        Next
        Sliderset_Target.InvalidateAllLookupCaches()
    End Sub
    Public Overrides Function ToString() As String
        Return Nombre
    End Function
    ''' <summary>Path del .osp en disco, o "Unknown" para un OSP que no vino de un archivo.
    ''' ⛔ SIN EXCEPCIÓN EN EL CAMINO NORMAL. <c>xml.BaseURI</c> es "" para todo XmlDocument que no se
    ''' cargó desde un archivo — el <c>DummyOSP</c> del build (BuildingForm) es exactamente ese caso —
    ''' y <c>New Uri("")</c> TIRA <c>UriFormatException</c>. El Try la tapaba y devolvía "Unknown", así
    ''' que el resultado era correcto pero CADA consulta pagaba una excepción. Y el build consulta este
    ''' Filename del dummy ~5 veces por proyecto y por peso — <c>Lee_SlidersAndShapes</c> →
    ''' <c>GetProjectFileSignature</c>, otra vez en <c>Load_and_Check_Shapedata</c>,
    ''' <c>GetShapeDataSignature</c> → <c>HighHeelSidecarLegacyPath</c>, <c>ReadhighHeel</c> y
    ''' <c>MarkShapeDataAsLoaded</c> —, o sea cientos de first-chance UriFormatException por batch.
    ''' El valor devuelto NO cambia: "" y cualquier BaseURI no absoluto siguen dando "Unknown".</summary>
    Public ReadOnly Property Filename As String
        Get
            If IsNothing(xml) Then Return "Unknown"
            Dim baseUri As String = xml.BaseURI
            If String.IsNullOrEmpty(baseUri) Then Return "Unknown"
            Dim parsed As Uri = Nothing
            If Not Uri.TryCreate(baseUri, UriKind.Absolute, parsed) Then Return "Unknown"
            Try
                Return parsed.LocalPath.Correct_Path_Separator
            Catch ex As Exception
                Return "Unknown"
            End Try
        End Get
    End Property

    Public ReadOnly Property Filename_WithoutPath As String
        Get
            Return IO.Path.GetFileName(Filename)
        End Get
    End Property
    Public ReadOnly Property Nombre As String
        Get
            Return IO.Path.GetFileNameWithoutExtension(Filename)
        End Get
    End Property

    Private Shared ReadOnly OldReferenceStringArray As String() = {"Old Reference"}
    Private Shared ReadOnly ClearReferenceStringArray As String() = {""}

End Class
Public Class SliderSet_Class
    Public Property Nodo As XmlNode
    Public Property OSDContent_Local As New OSD_Class(Me)
    Public Property OSDContent_External As New OSD_Class(Me)
    Public Property Unreadable_Project As Boolean = False
    Public Property Unreadable_NIF As Boolean = False
    Public Property NIFContent As New Nifcontent_Class_Manolo()
    Public Property ParentOSP As OSP_Project_Class
    Public Property Shapes As New List(Of Shape_class)

    ''' <summary>Ola 7e round 4 (r19k-01b): the project's shapes whose NIF block the app's loader does not take
    ''' (Nifcontent_Class_Manolo.TakesShape: particles, the water shader, Fallout 4's sky), set aside from Shapes - the list every
    ''' WM path edits, renders and builds - by SetAsideUntakenShapes. Their .osp node and their NIF block stay, so a save keeps them;
    ''' the preview lists them in its notice (NifRenderableShape.UntakenShapesOf of the same NIF); the Editor does not offer them.</summary>
    Public ReadOnly Property UntakenShapes As New List(Of Shape_class)

    ''' <summary>Ola 7g round 2 (p7g-01): THE PROJECT'S SHAPES - taken and set aside (Shapes, then UntakenShapes): every shape the .osp
    ''' lists and a save keeps, whatever the loader takes. The one owner of that set; its readers: the metadata lookup cache (a
    ''' &lt;Data&gt;'s shape, Slider_Data_class.RelatedShape, and a shape's local / external data flags - a set-aside shape's data are the
    ''' project's: the merge carries them, Make_Sliders_Local makes them local, the external .osd resolves through their shape's
    ''' DataFolder), ShapesInOspOrder and the name law (ShapeNameInProject). What the app draws, edits and builds reads Shapes.</summary>
    Public Function ProjectShapes() As IEnumerable(Of Shape_class)
        Return Shapes.Concat(UntakenShapes)
    End Function

    ''' <summary>Ola 7g (r19k-04): every shape of the project (ProjectShapes), in the .osp's order - the order SetAsideUntakenShapes
    ''' re-splits by and a merge carries them in.</summary>
    Public Function ShapesInOspOrder() As List(Of Shape_class)
        If UntakenShapes.Count = 0 Then Return Shapes.ToList()
        Dim nodos = Nodo.SelectNodes("Shape").Cast(Of XmlNode)().ToList()
        Return ProjectShapes().OrderBy(Function(s) nodos.IndexOf(s.Nodo)).ToList()
    End Function

    ''' <summary>Ola 7g (r19k-04): the NIF blocks of a project shape - a taken shape's block (Shape_class.RelatedNifShape), or every block of a set-aside shape's name (no taken block has it: NifShapesByLoaderLaw
    ''' .UntakenOnly). Empty for a shape the NIF does not have. ShapeRenameHelper.RenombrarIdentidad renames what this gives.</summary>
    Public Function NifBlocksOf(shape As Shape_class) As List(Of INiShape)
        Dim taken = shape.RelatedNifShape
        If taken IsNot Nothing Then Return New List(Of INiShape) From {taken}
        Dim r As New List(Of INiShape)
        If NIFContent Is Nothing OrElse Not UntakenShapes.Contains(shape) Then Return r
        For Each b In NIFContent.NifShapes
            If b?.Name IsNot Nothing AndAlso String.Equals(b.Name.String, shape.Nombre, StringComparison.OrdinalIgnoreCase) Then r.Add(b)
        Next
        Return r
    End Function

    ' ----------------- THE LAW OF A SHAPE NAME IN USE (ola 7g): one owner for every place that validates or makes a shape name -----------------
    ' Check_Unique_Shapename (the names Clone proposes and Split takes), ShapeRenameHelper.MotivoNombreInvalido (Rename and Clone) and
    ' the merge's NombreUnicoParaMerge. Since ola 7e r4 a set-aside shape (UntakenShapes) is out of Shapes but still the project's:
    ' its .osp node and its NIF block stay, so its name is in use. Outfit Studio checks a new name against the NIF's shape names
    ' (workNif.GetShapeNames, OutfitProject.cpp:2477-2483, cited at MotivoNombreInvalido).

    ''' <summary>The names and targets of the project's shapes, taken or set aside, other than <paramref name="excepto"/>.</summary>
    Private Function NamesInProject(excepto As Shape_class) As IEnumerable(Of String)
        Dim suyas As IEnumerable(Of Shape_class) = ProjectShapes()
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 12): the set-aside shapes left out (Shapes only, as before the 7g).
        If WM_RenderExtensions.GateMutantOn("g7-project-no-untaken") Then suyas = Shapes
#End If
        Return suyas.Where(Function(x) x IsNot excepto).SelectMany(Function(x) {x.Nombre, x.Target})
    End Function

    ''' <summary>The names of the NIF's shape blocks - also one its .osp does not list. <paramref name="excepto"/>'s own name is free for it: the blocks of that
    ''' name are its own (a set-aside shape's are every block of its name, NifBlocksOf; a name a taken and an untaken block share is the taken shape's,
    ''' NifShapesByLoaderLaw), so a rename that only changes case is valid.</summary>
    Private Function NamesInNif(excepto As Shape_class) As IEnumerable(Of String)
        If NIFContent Is Nothing Then Return Enumerable.Empty(Of String)()
        Dim bloques = NIFContent.NifShapes.Where(Function(b) b?.Name?.String IsNot Nothing)
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, cases 13 and 15): HEAD's rule (MotivoNombreInvalido's nifPropia) - only the
        ' shape's own TAKEN block is free for it; a block of its name that it does not resolve to (the untaken twin) counts.
        If WM_RenderExtensions.GateMutantOn("g7-nif-identity-only") Then
            Dim propio = excepto?.RelatedNifShape
            Return bloques.Where(Function(b) b IsNot propio).Select(Function(b) b.Name.String)
        End If
#End If
        Return bloques.Select(Function(b) b.Name.String).Where(Function(n) excepto Is Nothing OrElse Not String.Equals(n, excepto.Nombre, StringComparison.OrdinalIgnoreCase))
    End Function

    ''' <summary>THE NAMES IN USE: every name a shape cannot take, but <paramref name="excepto"/>'s own. To look up one, <see cref="ShapeNameFree"/>; to look up
    ''' many, a set of them (ShapeRenameHelper.NombresEnUso). Compared OrdinalIgnoreCase: how the app's caches resolve a shape.</summary>
    Public Function ShapeNamesInUse(Optional excepto As Shape_class = Nothing) As IEnumerable(Of String)
        Return NamesInProject(excepto).Concat(NamesInNif(excepto))
    End Function

    ''' <summary>A shape of the project other than <paramref name="excepto"/> has <paramref name="nombre"/> as its name or its target.</summary>
    Public Function ShapeNameInProject(nombre As String, Optional excepto As Shape_class = Nothing) As Boolean
        Return NamesInProject(excepto).Contains(nombre, StringComparer.OrdinalIgnoreCase)
    End Function

    ''' <summary>A shape block of the NIF, not <paramref name="excepto"/>'s own, is named <paramref name="nombre"/>.</summary>
    Public Function ShapeNameInNif(nombre As String, Optional excepto As Shape_class = Nothing) As Boolean
        Return NamesInNif(excepto).Contains(nombre, StringComparer.OrdinalIgnoreCase)
    End Function

    ''' <summary>No shape of the project and no shape block of the NIF has <paramref name="nombre"/>, but <paramref name="excepto"/>.</summary>
    Public Function ShapeNameFree(nombre As String, Optional excepto As Shape_class = Nothing) As Boolean
        Return Not ShapeNamesInUse(excepto).Contains(nombre, StringComparer.OrdinalIgnoreCase)
    End Function

    ''' <summary>Ola 7e round 5 (r19k-03): ONE walk of the NIF's shape blocks by the loader's law (Nifcontent_Class_Manolo.TakesShape),
    ''' for its two readers: Taken - each name's taken blocks, in block order (AsignarBloques: the block of each project shape) - and
    ''' UntakenOnly - the names no taken block has (SetAsideUntakenShapes). A name a taken block and an untaken one share is taken, so the
    ''' set-aside is exactly the index's complement.</summary>
    Private Function NifShapesByLoaderLaw() As (Taken As Dictionary(Of String, List(Of INiShape)), UntakenOnly As HashSet(Of String))
        Dim taken As New Dictionary(Of String, List(Of INiShape))(StringComparer.OrdinalIgnoreCase)
        Dim untaken As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If NIFContent IsNot Nothing Then
            For Each b In NIFContent.NifShapes
                If b Is Nothing OrElse b.Name Is Nothing OrElse String.IsNullOrWhiteSpace(b.Name.String) Then Continue For
                If Not NIFContent.TakesShape(b) Then untaken.Add(b.Name.String) : Continue For
                Dim suyos As List(Of INiShape) = Nothing
                If Not taken.TryGetValue(b.Name.String, suyos) Then suyos = New List(Of INiShape) : taken.Add(b.Name.String, suyos)
                suyos.Add(b)
            Next
        End If
        untaken.ExceptWith(taken.Keys)
        Return (taken, untaken)
    End Function

    ''' <summary>The NIF block of each project shape (Shape_class.BloqueDelNif), of the loaded NIF. A name the .osp gives once is its first taken
    ''' block. A name it gives more than once - Create from NIF wrote one &lt;Shape&gt; for each block, in block order - is the first with the first
    ''' block, the second with the second, and so on. A shape keeps the block it has while that block is in the NIF with the shape's name: when a
    ''' block leaves before its shape (MergeShapesHelper.Merge), the others do not move. A shape without a block of its own left takes the first.</summary>
    Private Sub AsignarBloques()
        Dim tomados = NifShapesByLoaderLaw().Taken
        For Each grupo In ProjectShapes().GroupBy(Function(s) s.Nombre, StringComparer.OrdinalIgnoreCase)
            Dim bloques As List(Of INiShape) = Nothing
            If Not tomados.TryGetValue(grupo.Key, bloques) Then
                For Each s In grupo : s.BloqueDelNif = Nothing : Next
                Continue For
            End If
            Dim libres = bloques.ToList()
            Dim sinBloque As New List(Of Shape_class)
            For Each s In grupo
                If s.BloqueDelNif Is Nothing OrElse Not libres.Remove(s.BloqueDelNif) Then sinBloque.Add(s)
            Next
            For i = 0 To sinBloque.Count - 1
                sinBloque(i).BloqueDelNif = If(i < libres.Count, libres(i), bloques(0))
            Next
        Next
    End Sub

    ''' <summary>The NIF is another one (a load, a restore, an unload): no shape keeps a block of the one before.</summary>
    Friend Sub SoltarBloques()
        For Each s In ProjectShapes() : s.BloqueDelNif = Nothing : Next
        InvalidateShapeDataLookupCache()
    End Sub

    ''' <summary><paramref name="shape"/> is the first project shape of its name: the one the physics XML and the ReferenceInfo, which name a shape, name.</summary>
    Friend Function EsLaPrimeraDeSuNombre(shape As Shape_class) As Boolean
        Return ProjectShapes().First(Function(s) s Is shape OrElse s.Nombre.Equals(shape.Nombre, StringComparison.OrdinalIgnoreCase)) Is shape
    End Function

    ''' <summary>Ola 7e round 4 (r19k-01b): splits the project's shapes by the loaded NIF - a shape whose name no block the loader takes
    ''' has (NifShapesByLoaderLaw.UntakenOnly, round 5) goes to UntakenShapes, the rest stay in Shapes, in the .osp's order. A shape the NIF does not have at all stays in Shapes (its
    ''' check, "Shape without Nif", is the load's). Run where the shapes or the NIF change: Lee_SlidersAndShapes, the shape data's load
    ''' and a merge's restore. With no untaken block it changes nothing.</summary>
    Public Sub SetAsideUntakenShapes()
#If DEBUG Then
        ' Ola 7e tester (WmMismaEscenaGate --create-from-nif --sse, osp water): nothing set aside (round 3).
        If WM_RenderExtensions.GateMutantOn("wm-no-setaside") Then Exit Sub
#End If
        Dim fuera As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        ' Ola 7e round 5 (r19k-03): the names no TAKEN block has - the complement of the name index (the same walk). A name a taken
        ' block shares with an untaken one (a BSTriShape and a NiParticleSystem both "X") stays in Shapes, editable, as in HEAD.
        fuera.UnionWith(NifShapesByLoaderLaw().UntakenOnly)
#If DEBUG Then
        ' Ola 7e tester (WmMismaEscenaGate --create-from-nif --sse, osp dup): round 4's rule - every untaken block's name, the taken
        ' ones not subtracted (r19k-03 undone).
        If WM_RenderExtensions.GateMutantOn("wm-setaside-old-rule") AndAlso NIFContent IsNot Nothing Then
            For Each b In NIFContent.NifShapes
                If b?.Name Is Nothing OrElse String.IsNullOrWhiteSpace(b.Name.String) Then Continue For
                If Not NIFContent.TakesShape(b) Then fuera.Add(b.Name.String)
            Next
        End If
#End If
        If fuera.Count = 0 AndAlso UntakenShapes.Count = 0 Then Exit Sub
        If UntakenShapes.Count > 0 Then
            ' Set aside by an earlier NIF: back with the others in the .osp's order, then split again by this one.
            Dim todas = ShapesInOspOrder()
            Shapes.Clear()
            Shapes.AddRange(todas)
            UntakenShapes.Clear()
        End If
        For Each s In Shapes.Where(Function(x) fuera.Contains(x.Nombre)).ToList()
            Shapes.Remove(s)
            UntakenShapes.Add(s)
        Next
    End Sub
    Public Property Sliders As New List(Of Slider_class)
    Public Property HighHeelHeight As Double = 0
    ''' <summary>True = HighHeelHeight es INTENCIÓN (sidecar del proyecto o edición del usuario), no
    ''' una detección. Es lo que hace representable un 0 explícito: sin este bit, "valor 0" y "no hay
    ''' valor" se codificaban igual (sidecar ausente) y la autodetección resucitaba el 0.</summary>
    Public Property HighHeelAuthored As Boolean = False
    Public Property ShapeDataLoaded As Boolean = False

    ''' <summary>LayeringSession: los pesos de hueso que tenia cada forma (por target) antes de que la herramienta de capas le copiara los de la
    ''' prenda de encima. En memoria: volver a correrla parte de estos; al recargar el proyecto se pierden y los guardados son los originales.</summary>
    Friend ReadOnly Property LayeringPesosOriginales As New Dictionary(Of String, LayeringSession.PesosCopiados)(StringComparer.OrdinalIgnoreCase)
    ''' <summary>LayeringSession: el orden y el papel que el usuario le dio a cada forma (por target) la ultima vez, para volver a abrir la ventana igual. En memoria:
    ''' dura lo que el proyecto abierto en el editor.</summary>
    Friend Property LayeringPapeles As New Dictionary(Of String, LayeringSession.Papel)(StringComparer.OrdinalIgnoreCase)
    Public Property LastShapeDataSignature As String = ""
    Public Property LastShapeDataAccessUtc As Date = Date.MinValue
    Public Property LastProjectFileSignature As String = ""
    ''' <summary>
    ''' Paths of .bgsm/.bgem files referenced by the NIF, captured after each successful load.
    ''' Persisted across UnloadShapeData so GetShapeDataSignature can detect material changes
    ''' between loads (the file-state signature includes these paths starting from the second load).
    ''' </summary>
    Public CachedMaterialPaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private _MetadataLookupCacheValid As Boolean = False
    Private _ShapeDataLookupCacheValid As Boolean = False
    ' Protege el rebuild lazy de los lookup caches. El render paraleliza ResolveMorphPlan
    ' cross-shape (FO4_Base_Library PipelineStep_Morphs → Parallel.ForEach), y varias shapes
    ' pueden disparar EnsureMetadataLookupCache/EnsureShapeDataLookupCache a la vez. Sin lock,
    ' el TryAdd concurrente sobre un Dictionary no-concurrente corrompe su estado interno
    ' (InvalidOperationException). Mismo patrón que NpcMorphResolver._triCache y
    ' BodySlideTriResolver._pirtCache. Las invalidaciones corren en el hilo UI, que durante
    ' el Parallel.ForEach está bloqueado en el join → no compiten con el rebuild.
    Private ReadOnly _lookupCacheLock As New Object

    Private _ShapeByTargetCache As New Dictionary(Of String, Shape_class)(StringComparer.OrdinalIgnoreCase)
    Private _ShapeHasLocalCache As New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)
    Private _ShapeHasExternalCache As New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)

    Private _LocalOsdBlocksByNameCache As New Dictionary(Of String, List(Of OSD_Block_Class))(StringComparer.OrdinalIgnoreCase)
    Private _ExternalOsdBlocksByNameCache As New Dictionary(Of String, List(Of OSD_Block_Class))(StringComparer.OrdinalIgnoreCase)
    Public Property BypassDiskShapeDataLoad As Boolean = False
    ''' <summary>SSE HDT-SMP XML physics content. Nothing = no physics. Parallel to BSClothExtraData for FO4.</summary>
    Public Property PhysicsXmlContent As String = Nothing

    Public Sub InvalidateMetadataLookupCache()
        _MetadataLookupCacheValid = False
    End Sub

    Public Sub InvalidateShapeDataLookupCache()
        _ShapeDataLookupCacheValid = False
        ' C-3: Invalidate cached morph diffs so LoadMorphTargets rebuilds them on next use
        For Each shp In Shapes
            shp.MorphDiffs = Nothing
        Next
        ' CRITICAL: Vaciar los dicts cacheados. Si no, las referencias a los
        ' OSD_Block_Class del OSD viejo mantienen VIVOS los morph
        ' blocks despues de que UnloadShapeData haya reemplazado OSDContent (los bloques
        ' del NIF los suelta SoltarBloques).
        ' Sin este clear, en un bulk deep load que toca cada sliderset una sola vez,
        ' los viejos nunca se rebuildeaban y todo se acumulaba en el heap -> ~15MB/slider
        ' de leak acumulado hasta tirar la RAM.
        _LocalOsdBlocksByNameCache.Clear()
        _ExternalOsdBlocksByNameCache.Clear()
    End Sub
    Public Sub RebuildShapeDataLookupCache()
        _ShapeDataLookupCacheValid = False
        EnsureShapeDataLookupCache()
    End Sub
    Public Sub InvalidateAllLookupCaches()
        _MetadataLookupCacheValid = False
        InvalidateShapeDataLookupCache()  ' also clears MorphDiffs on all shapes
    End Sub

    Private Sub EnsureMetadataLookupCache()
        If _MetadataLookupCacheValid Then Exit Sub
        SyncLock _lookupCacheLock
            If _MetadataLookupCacheValid Then Exit Sub

            _ShapeByTargetCache = New Dictionary(Of String, Shape_class)(StringComparer.OrdinalIgnoreCase)
            _ShapeHasLocalCache = New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)
            _ShapeHasExternalCache = New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)

            ' The project's shapes, taken and set aside (ProjectShapes; ola 7g round 2, p7g-01): a set-aside shape's data are the
            ' project's (RelatedShape, Related_Slider_data, IsExternal / HasLocal). Taken first, so a target both lists share is the
            ' taken shape's.
            Dim formasCache As IEnumerable(Of Shape_class) = ProjectShapes()
#If DEBUG Then
            ' Ola 7g round 2 tester (WmMismaEscenaGate --ola7g, R2-1 / R2-3): the cache as before the round 2 - the taken shapes only.
            If WM_RenderExtensions.GateMutantOn("g7-cache-taken-only") Then formasCache = Shapes
#End If
            For Each shap In formasCache
                _ShapeByTargetCache.TryAdd(shap.Target, shap)
                _ShapeHasLocalCache.TryAdd(shap.Target, False)
                _ShapeHasExternalCache.TryAdd(shap.Target, False)
            Next

            For Each slid In Sliders
                For Each dat In slid.Datas
                    If String.IsNullOrWhiteSpace(dat.Target) Then Continue For

                    If dat.Islocal Then
                        If _ShapeHasLocalCache.ContainsKey(dat.Target) Then _ShapeHasLocalCache(dat.Target) = True
                    Else
                        If _ShapeHasExternalCache.ContainsKey(dat.Target) Then _ShapeHasExternalCache(dat.Target) = True
                    End If
                Next
            Next

            _MetadataLookupCacheValid = True
        End SyncLock
    End Sub

    Private Sub EnsureShapeDataLookupCache()
        If _ShapeDataLookupCacheValid Then Exit Sub
        SyncLock _lookupCacheLock
            If _ShapeDataLookupCacheValid Then Exit Sub
            EnsureShapeDataLookupCacheCore()
        End SyncLock
    End Sub

    Private Sub EnsureShapeDataLookupCacheCore()
        _LocalOsdBlocksByNameCache = New Dictionary(Of String, List(Of OSD_Block_Class))(StringComparer.OrdinalIgnoreCase)
        _ExternalOsdBlocksByNameCache = New Dictionary(Of String, List(Of OSD_Block_Class))(StringComparer.OrdinalIgnoreCase)

        If ShapeDataLoaded = False Then Exit Sub

        If Not IsNothing(NIFContent) AndAlso Not IsNothing(NIFContent.NifShapes) Then
            ' Ola 7e rounds 4-5 (r19k-01b, r19k-03): the taken half of the one walk by the loader's law (NifShapesByLoaderLaw: TakesShape -
            ' the class, its geometry and a shader with a material), whose other half SetAsideUntakenShapes reads. Editor_Form /
            ' MergeShapesHelper / PhysicsWeightCollapseHelper that need BSTriShape-specific paths must TryCast at the access site.
            AsignarBloques()
        End If

        If Not IsNothing(OSDContent_Local) AndAlso Not IsNothing(OSDContent_Local.Blocks) Then
            For Each block In OSDContent_Local.Blocks
                If IsNothing(block) OrElse String.IsNullOrWhiteSpace(block.BlockName) Then Continue For

                Dim value As List(Of OSD_Block_Class) = Nothing
                If Not _LocalOsdBlocksByNameCache.TryGetValue(block.BlockName, value) Then
                    value = New List(Of OSD_Block_Class)
                    _LocalOsdBlocksByNameCache.Add(block.BlockName, value)
                End If

                value.Add(block)
            Next
        End If

        If Not IsNothing(OSDContent_External) AndAlso Not IsNothing(OSDContent_External.Blocks) Then
            For Each block In OSDContent_External.Blocks
                If IsNothing(block) OrElse String.IsNullOrWhiteSpace(block.BlockName) Then Continue For

                Dim value As List(Of OSD_Block_Class) = Nothing
                If Not _ExternalOsdBlocksByNameCache.TryGetValue(block.BlockName, value) Then
                    value = New List(Of OSD_Block_Class)
                    _ExternalOsdBlocksByNameCache.Add(block.BlockName, value)
                End If

                value.Add(block)
            Next
        End If

        _ShapeDataLookupCacheValid = True
    End Sub
    Friend Function GetShapeByTargetCached(target As String) As Shape_class
        EnsureMetadataLookupCache()
        Dim result As Shape_class = Nothing
        If _ShapeByTargetCache.TryGetValue(target, result) Then Return result
        Return Nothing
    End Function

    ''' <summary>The NIF block of <paramref name="shape"/> (AsignarBloques); Nothing while the shape data is not loaded.</summary>
    Friend Function BloqueDe(shape As Shape_class) As INiShape
        EnsureShapeDataLookupCache()
        Return If(_ShapeDataLookupCacheValid, shape.BloqueDelNif, Nothing)
    End Function

    ''' <summary>
    ''' Saca un bloque de los caches por nombre sin invalidarlos. Invalidar entero obligaba a
    ''' reconstruirlos recorriendo el .osd externo COMPLETO (miles de bloques en CBBE) una vez por cada
    ''' shape zapeada del build.
    ''' </summary>
    Friend Sub ForgetOsdBlockFromCaches(block As OSD_Block_Class)
        If block Is Nothing OrElse Not _ShapeDataLookupCacheValid Then Exit Sub
        Dim key = block.BlockName
        If String.IsNullOrWhiteSpace(key) Then Exit Sub
        Dim lst As List(Of OSD_Block_Class) = Nothing
        If _LocalOsdBlocksByNameCache.TryGetValue(key, lst) Then lst.Remove(block)
        If _ExternalOsdBlocksByNameCache.TryGetValue(key, lst) Then lst.Remove(block)
    End Sub

    Friend Function GetLocalOsdBlocksByNameCached(name As String) As IEnumerable(Of OSD_Block_Class)
        EnsureShapeDataLookupCache()
        Dim result As List(Of OSD_Block_Class) = Nothing
        If _LocalOsdBlocksByNameCache.TryGetValue(name, result) Then Return result
        Return Enumerable.Empty(Of OSD_Block_Class)()
    End Function

    Friend Function GetExternalOsdBlocksByNameCached(name As String) As IEnumerable(Of OSD_Block_Class)
        EnsureShapeDataLookupCache()
        Dim result As List(Of OSD_Block_Class) = Nothing
        If _ExternalOsdBlocksByNameCache.TryGetValue(name, result) Then Return result
        Return Enumerable.Empty(Of OSD_Block_Class)()
    End Function

    Friend Function GetShapeHasLocalCached(target As String) As Boolean
        EnsureMetadataLookupCache()
        Dim result As Boolean = False
        If _ShapeHasLocalCache.TryGetValue(target, result) Then Return result
        Return False
    End Function

    Friend Function GetShapeHasExternalCached(target As String) As Boolean
        EnsureMetadataLookupCache()
        Dim result As Boolean = False
        If _ShapeHasExternalCache.TryGetValue(target, result) Then Return result
        Return False
    End Function
    Private Shared Function BuildFileStateSignature(fullPath As String) As String
        Dim normalized As String = ""
        If Not String.IsNullOrWhiteSpace(fullPath) Then normalized = Correct_Path_Separator(fullPath)

        If String.IsNullOrWhiteSpace(normalized) Then Return "|0|-1|0"
        If IO.File.Exists(normalized) = False Then Return normalized & "|0|-1|0"

        Dim info As New IO.FileInfo(normalized)
        Return normalized & "|1|" &
           info.Length.ToString(Global.System.Globalization.CultureInfo.InvariantCulture) & "|" &
           info.LastWriteTimeUtc.Ticks.ToString(Global.System.Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Function GetProjectFileSignature() As String
        If IsNothing(ParentOSP) Then Return ""
        Return BuildFileStateSignature(ParentOSP.Filename)
    End Function

    Public Function GetShapeDataSignature() As String
        Dim files As New List(Of String) From {SourceFileFullPath}

        files.AddRange(OsdLocalFullPath)
        files.AddRange(OsdExternalFullPath)

        ' Los DOS paths del sidecar (el canónico y el histórico, que sigue siendo fallback de
        ' lectura). El .txt de SALIDA queda FUERA a propósito: sólo se lee como último recurso de
        ' import y ya no puede pisar un valor autorizado, así que tenerlo acá sólo lograba que cada
        ' build invalidara el cache de su propio proyecto y forzara una recarga completa de NIF+OSD.
        ' Contrapartida asumida: editarlo a mano desde fuera exige un Refresh para que se vea.
        files.Add(HighHeelSidecarPath)
        files.Add(HighHeelSidecarLegacyPath)

        Select Case Config_App.Current.Game
            Case Config_App.Game_Enum.Skyrim
                files.Add(IO.Path.ChangeExtension(SourceFileFullPath, ".xml"))
                files.Add(OutputFullPathBase & ".xml")
        End Select

        ' Include .bgsm/.bgem paths captured at last load time so that material edits on
        ' disk invalidate the cache without requiring a NIF change (Finding 4).
        ' CachedMaterialPaths is empty on the very first load; from the second load onward
        ' it reflects the materials the NIF referenced when it was last deserialized.
        files.AddRange(CachedMaterialPaths)

        Return String.Join(vbLf,
        files _
        .Where(Function(pf) Not String.IsNullOrWhiteSpace(pf)) _
        .Select(Function(pf) Correct_Path_Separator(pf)) _
        .Distinct(StringComparer.OrdinalIgnoreCase) _
        .OrderBy(Function(pf) pf.ToUpperInvariant()) _
        .Select(Function(pf) BuildFileStateSignature(pf)))
    End Function

    Public Sub MarkShapeDataAsLoaded()
        ' Capture material file paths from the newly loaded NIF so that future calls to
        ' GetShapeDataSignature() can detect .bgsm/.bgem changes without reloading the NIF first.
        CachedMaterialPaths.Clear()
        If NIFContent IsNot Nothing Then
            For Each rm In NIFContent.Materiales().Select(Function(x) x.Material)
                If rm IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rm.path) Then
                    CachedMaterialPaths.Add(rm.path)
                End If
            Next
        End If
        LastShapeDataSignature = GetShapeDataSignature()
        ShapeDataLoaded = True
        LastShapeDataAccessUtc = Date.UtcNow
        OSP_Project_Class.RememberLoadedShapeDataSlot(Me)
    End Sub

    Public Sub UnloadShapeData(Optional clearFileSignatures As Boolean = False)
        WM_RenderExtensions.ReleaseViewsOf(Me)
        OSP_Project_Class.ForgetLoadedShapeDataSlot(Me)
        SoltarBloques()

        ' Limpieza explicita ANTES de soltar la referencia. NiflySharp.NifFile.Clear()
        ' vacia Blocks + Header.strings/blockTypes/blockTypeIndices/blockSizes. Sin
        ' este clear, en bulk con pause=True el heap managed se reduce correctamente
        ' al reemplazar NIFContent, pero el working set committed no se devuelve al OS
        ' hasta que haya presion (le quedan paginas LOH retenidas). El Clear() promueve
        ' a colectable los objetos internos (vertex buffers, skin data, bone weight
        ' arrays) ANTES del reemplazo para que el proximo Gen2 compacting las libere.
        Try
            If NIFContent IsNot Nothing Then NIFContent.Clear()
        Catch
        End Try
        Try
            If OSDContent_Local IsNot Nothing AndAlso OSDContent_Local.Blocks IsNot Nothing Then OSDContent_Local.Blocks.Clear()
        Catch
        End Try
        Try
            If OSDContent_External IsNot Nothing AndAlso OSDContent_External.Blocks IsNot Nothing Then OSDContent_External.Blocks.Clear()
        Catch
        End Try
        ' Los materiales del viejo NIFContent: los FO4UnifiedMaterial_Class tienen
        ' byte[] del BGSM/BGEM parseado. Si alguna estructura de NiflySharp los
        ' retiene via el shader ref, limpiar explicitamente ayuda.
        Try
            NIFContent?.VaciarMateriales()
        Catch
        End Try

        OSDContent_Local = New OSD_Class(Me)
        OSDContent_External = New OSD_Class(Me)
        NIFContent = New Nifcontent_Class_Manolo()
        PhysicsXmlContent = Nothing
        HighHeelHeight = 0
        HighHeelAuthored = False
        ShapeDataLoaded = False
        InvalidateAllLookupCaches()

        If clearFileSignatures Then
            LastShapeDataSignature = ""
            Unreadable_NIF = False
        End If
    End Sub

    Public ReadOnly Property IsHighHeel As Boolean
        Get
            Return HighHeelHeight <> 0
        End Get
    End Property

    ''' <summary>Path CANÓNICO del sidecar de tacones del proyecto: EL MISMO que escribe
    ''' Save_Shapedatas. El lector construía otro (ShapeData\&lt;osp&gt;\&lt;nombre&gt;.hht) que sólo
    ''' coincide en proyectos pasados por Update_Names; en el resto WM escribía un archivo que nadie
    ''' leía y leía uno que nadie escribía — de ahí que el merge y los proyectos adoptados perdieran
    ''' el valor.</summary>
    Public ReadOnly Property HighHeelSidecarPath As String
        Get
            Return IO.Path.ChangeExtension(SourceFileFullPath, ".hht")
        End Get
    End Property

    ''' <summary>Path HISTÓRICO del sidecar. SÓLO lectura, para no perder los .hht que escribieron
    ''' versiones anteriores; al persistir se consolida en el canónico y este se borra.</summary>
    Public ReadOnly Property HighHeelSidecarLegacyPath As String
        Get
            If IsNothing(ParentOSP) Then Return ""
            Return IO.Path.Combine(IO.Path.Combine(Directorios.ShapedataRoot, ParentOSP.Nombre), Me.Nombre + ".hht")
        End Get
    End Property

    ''' <summary>Efectivo GARANTIZADO, sin depender de que la shapedata esté cargada. Hace falta
    ''' porque la lista descarga cada sliderset justo después de cargarlo y UnloadShapeData pone el
    ''' campo en 0: quien leía el campo crudo (el build interno) horneaba 0 y BORRABA los tacones.
    ''' Resuelve por sidecar primero — no necesita el NIF — y, si no hay, carga la shapedata, que resuelve
    ''' con la función completa (<see cref="ReadhighHeel"/>) en los dos juegos: en Skyrim el valor vive en
    ''' el NIF fuente y en Fallout 4 puede estar en ese NIF, en los json o en un .txt.</summary>
    Public Function ResolveEffectiveHighHeel(Optional context As ProjectLoadContext = Nothing) As Double
        If ShapeDataLoaded Then Return HighHeelHeight
        Dim v As Double
        If LeerSidecarDeTacones(v) Then Return v
#If DEBUG Then
        ' WmMismaEscenaGate --mode repeated-names [heels build]: the height by the json alone, as it was
        If WM_RenderExtensions.GateMutantOn("wm-heels-unloaded") Then
            HighHeels.Registry.TryGet(IO.Path.GetRelativePath(Directorios.Fallout4data, OutputFullPathBase & ".nif"), v)
            Return v
        End If
#End If
        Dim self As SliderSet_Class = Me
        If OSP_Project_Class.Load_and_Check_Shapedata(self, context) Then Return HighHeelHeight
        Return 0
    End Function

    ''' <summary>La altura AUTORIZADA: el sidecar .hht del proyecto (el canónico, y si no el del path histórico). False si no hay ninguno.</summary>
    Private Function LeerSidecarDeTacones(ByRef altura As Double) As Boolean
        If HighHeels.TryReadHeightFile(HighHeelSidecarPath, altura) Then Return True
        Dim legacy As String = HighHeelSidecarLegacyPath
        Return legacy.Length > 0 AndAlso HighHeels.TryReadHeightFile(legacy, altura)
    End Function

    ''' <summary>Los DOS campos que el canónico mantiene por slider. <c>NaN</c> = el campo quedó en el
    ''' centinela, o sea que ningún <c>&lt;SetSlider&gt;</c> lo escribió y hay que caer al default del
    ''' propio slider.</summary>
    Public Structure ParDePreset
        Public Big As Single
        Public Small As Single
    End Structure

    ''' <summary>
    ''' Pliega el preset a <c>nombre → (big, small)</c> en UNA pasada, en orden de documento.
    '''
    ''' Es exactamente el modelo del canónico (dos campos por slider, cada entrada pisa el suyo, gana
    ''' la última) — sólo que materializado una vez en vez de recalculado por slider.
    '''
    ''' ⛔ PERF, medido: <c>ResolvePresetValue</c> recorría TODAS las entradas del preset por CADA
    ''' slider, y <see cref="SetPreset"/> la llama hasta dos veces por slider más una vez por zap con
    ''' toggles ⇒ O(nSliders × nEntradas). Y no son las entradas del archivo: en el editor
    ''' <c>Actualiza_Preset</c> arma la lista con el catálogo ENTERO × 3 tallas más los sliders del
    ''' proyecto × 3. Medido sobre `Dracania` (187 sliders, 1.161 entradas): <b>9,31 ms por
    ''' SetPreset</b>, y eso corre en cada cambio de preset Y en cada arrastre de trackbar.
    ''' Con el pliegue queda O(nSliders + nEntradas).
    '''
    ''' ⚠️ Se pliega POR LLAMADA, no se cachea: el editor muta <c>Selected_Preset</c> in place
    ''' conservando la misma referencia, así que cualquier caché por identidad de objeto quedaría
    ''' viejo justo en el caso que importa.
    ''' </summary>
    Friend Shared Function PliegaPreset(Preset As SlidersPreset_Class) As Dictionary(Of String, ParDePreset)
        If IsNothing(Preset) OrElse IsNothing(Preset.Sliders) Then Return Nothing
        Dim d As New Dictionary(Of String, ParDePreset)(Preset.Sliders.Count, StringComparer.OrdinalIgnoreCase)
        For Each pf In Preset.Sliders
            If pf Is Nothing OrElse pf.Name Is Nothing Then Continue For
            Dim par As ParDePreset = Nothing
            If Not d.TryGetValue(pf.Name, par) Then
                ' Centinela: NaN en vez del -10000 del canónico. Un preset puede traer -10000 como
                ' valor real de un slider (nada lo prohíbe) y ahí el centinela numérico se confundiría
                ' con un dato.
                par.Big = Single.NaN
                par.Small = Single.NaN
            End If
            Select Case pf.Size
                Case WM_Config.SliderSize.Small
                    par.Small = pf.Value
                Case WM_Config.SliderSize.Big
                    par.Big = pf.Value
                Case Else   ' Default == el `both` canónico: pisa los DOS campos.
                    par.Big = pf.Value
                    par.Small = pf.Value
            End Select
            d(pf.Name) = par
        Next
        Return d
    End Function

    ''' <summary>
    ''' Qué campos hay que ESCRIBIR en el .xml de un preset, para este outfit. Devuelve
    ''' <c>nombre → (big, small)</c> con <c>NaN</c> en el campo que NO se emite.
    '''
    ''' ⭐ Es la ley del canónico (<c>SliderManager::SavePreset</c>, SliderManager.h):
    ''' <code>
    ''' for (s : slidersBig) {
    '''     if (SliderHasChanged(s.name, true))  SetSliderPreset(preset, s.name, s.value);
    '''     else                                 ClearSlider(preset, s.name, true);
    '''     ... idem small ...
    ''' }
    ''' </code>
    ''' con <c>SliderHasChanged = (defValue != value)</c>, y después
    ''' <c>PresetCollection::SavePreset</c> emite sólo los campos distintos del centinela.
    '''
    ''' ⛔ Lo que corrige: WM escribía TODOS los sliders. Eso FIJA valores de sliders que el usuario
    ''' nunca tocó, tomados del outfit abierto al guardar; aplicado a OTRO outfit le pisan sus propios
    ''' defaults, donde un preset de BodySlide los deja caer.
    '''
    ''' Tres detalles que son fáciles de perder:
    ''' <list type="bullet">
    ''' <item>El recorrido es por los sliders del OUTFIT, no por el catálogo: un slider catalogado que
    '''   este proyecto no tiene no se escribe ni se borra.</item>
    ''' <item><paramref name="previo"/> es lo que el archivo ya traía, y se CONSERVA para los sliders
    '''   ajenos a este outfit — el canónico arranca del mapa que cargó del disco.</item>
    ''' <item>El baseline es <see cref="Slider_class.Default_Setting"/> (el default crudo), no
    '''   <c>EffectiveDefault</c>: el flip de zapToggles ocurre en el build sobre una copia y no toca
    '''   el <c>defValue</c> contra el que compara el editor.</item>
    ''' </list>
    '''
    ''' ⚠️ No se replica el segundo término de <c>SliderHasChanged</c>, <c>(changed &amp;&amp; zap)</c>:
    ''' un zap que el usuario movió y devolvió a su default el canónico igual lo escribe. WM no lleva
    ''' un flag de "esta trackbar se tocó". No cambia la geometría de este outfit (ausente ⇒ mismo
    ''' default); sólo se nota aplicando el preset a otro cuyo default para ese zap difiera.
    ''' </summary>
    ''' <param name="esExcluido">Nombres que el usuario destildó por categoría: se BORRAN del archivo,
    ''' que es lo que pasaba antes por reescribirlo entero desde cero.</param>
    Public Function PliegaPresetParaGuardar(previo As SlidersPreset_Class,
                                            actual As SlidersPreset_Class,
                                            esExcluido As Func(Of String, Boolean)) As Dictionary(Of String, ParDePreset)
        ' 1) Semilla con lo que ya estaba en el archivo (mismo last-wins que el lector).
        Dim salida = PliegaPreset(previo)
        If salida Is Nothing Then salida = New Dictionary(Of String, ParDePreset)(StringComparer.OrdinalIgnoreCase)

        ' 2) Lo que el editor muestra ahora.
        Dim ahora = PliegaPreset(actual)

        ' 3) La ley, sólo sobre los sliders de ESTE outfit.
        For Each sl In Sliders
            Dim nom = sl.Nombre
            If nom Is Nothing Then Continue For
            If esExcluido IsNot Nothing AndAlso esExcluido(nom) Then
                salida.Remove(nom)
                Continue For
            End If
            Dim cur As ParDePreset = Nothing
            If ahora Is Nothing OrElse Not ahora.TryGetValue(nom, cur) Then Continue For

            Dim par As ParDePreset = Nothing
            If Not salida.TryGetValue(nom, par) Then
                par.Big = Single.NaN
                par.Small = Single.NaN
            End If
            If Not Single.IsNaN(cur.Big) Then
                par.Big = If(cur.Big <> sl.Default_Setting(WM_Config.SliderSize.Big), cur.Big, Single.NaN)
            End If
            If Not Single.IsNaN(cur.Small) Then
                par.Small = If(cur.Small <> sl.Default_Setting(WM_Config.SliderSize.Small), cur.Small, Single.NaN)
            End If

            If Single.IsNaN(par.Big) AndAlso Single.IsNaN(par.Small) Then
                salida.Remove(nom)
            Else
                salida(nom) = par
            End If
        Next
        Return salida
    End Function

    ''' <summary>
    ''' Fija el valor vivo de cada slider para el peso pedido, y ADEMAS deja resuelto
    ''' <see cref="Slider_class.Zap_Setting_Big"/>: los ZAPS se deciden SIEMPRE con el valor BIG y
    ''' el MISMO conjunto de vertices se borra de los dos pesos — `zapIdxAll` se llena unicamente en
    ''' la rama `vbig` (BodySlideApp.cpp) y ese mismo `shapeZapIdx` se aplica a `nifBig` y
    ''' a `nifSmall`. Decidir el zap por size hacia que `_0` y `_1`
    ''' tuvieran topologias distintas y que el .tri quedara indexado contra una sola de las dos.
    ''' </summary>
    Public Sub SetPreset(Preset As SlidersPreset_Class, Weight As WM_Config.SliderSize)
        Dim plegado = PliegaPreset(Preset)
        ApplyZapToggles(plegado)
        For Each slid In Sliders
            slid.Current_Setting = ResolvePresetValue(slid, plegado, Weight)
            slid.Zap_Setting_Big = If(slid.IsZap AndAlso Weight <> WM_Config.SliderSize.Big,
                                      ResolvePresetValue(slid, plegado, WM_Config.SliderSize.Big),
                                      slid.Current_Setting)
        Next
    End Sub

    ''' <summary>
    ''' Pre-pase de zapToggles, replica de BodySlideApp.cpp (la fase 0 de BuildListBodies,
    ''' ANTES de aplicar ningun slider):
    ''' <code>
    ''' for (s = 0; s &lt; currentSet.size(); s++) {
    '''     if (currentSet[s].bClamp) { clamps.push_back(s); continue; }
    '''     if (currentSet[s].bZap &amp;&amp; !currentSet[s].bUV) {
    '''         float vbig = GetBigPresetValue(preset, name, defBigValue / 100.0f);
    '''         ... // overrides del usuario
    '''         if (vbig != currentSet[s].defBigValue / 100.0f)
    '''             for (auto&amp; t : zapToggles) { slider = currentSet[t];
    '''                 slider.defBigValue = 100.0f - slider.defBigValue;
    '''                 slider.defSmallValue = 100.0f - slider.defSmallValue; }
    '''     }
    ''' }
    ''' </code>
    ''' Cuatro detalles que NO son adorno:
    ''' <list type="number">
    ''' <item>El disparador es <c>BIG</c> siempre, en los dos pesos - igual que la decision del zap.</item>
    ''' <item>Los CLAMP hacen <c>continue</c> antes de mirar el zap, asi que un clamp nunca dispara.</item>
    ''' <item>El pase es SECUENCIAL y lee el default ya volteado por iteraciones anteriores
    '''       (<c>currentSet[s].defBigValue</c> es el mutado): un zap que ya fue volteado compara su
    '''       valor contra su default NUEVO, no contra el del archivo. Por eso aca se compara contra
    '''       <see cref="Slider_class.EffectiveDefault"/> y no contra el crudo.</item>
    ''' <item>Dos zaps que apuntan al mismo destino lo voltean DOS veces = queda como estaba; de ahi
    '''       el <c>Not</c> en vez de un <c>True</c>.</item>
    ''' </list>
    ''' El lookup del destino es <c>SliderSet::operator[](const std::string&amp;)</c> (SliderSet.h),
    ''' que compara con <c>==</c> de std::string: ORDINAL y sensible a mayusculas. Un nombre que no
    ''' existe devuelve un slider estatico <c>Empty</c> - mutarlo no hace nada - asi que aca un
    ''' destino desconocido simplemente se ignora.
    ''' </summary>
    Private Sub ApplyZapToggles(plegado As Dictionary(Of String, ParDePreset))
        Dim lista = Sliders
        If lista Is Nothing OrElse lista.Count = 0 Then Return

        ' Estado limpio: el flip es POR CONSTRUCCION, no se acumula entre pesos ni entre presets.
        For Each slid In lista
            slid.ZapToggleFlipped = False
        Next

        ' first-wins ordinal, que es lo que hace el operator[] canonico al devolver el primer match.
        Dim porNombre As New Dictionary(Of String, Slider_class)(StringComparer.Ordinal)
        For Each slid In lista
            If Not porNombre.ContainsKey(slid.Nombre) Then porNombre.Add(slid.Nombre, slid)
        Next

        For Each slid In lista
            If slid.IsClamp Then Continue For
            If Not slid.IsZap OrElse slid.IsUV Then Continue For
            Dim toggles = slid.ZapToggles
            If toggles.Length = 0 Then Continue For

            Dim vbig As Single = ResolvePresetValue(slid, plegado, WM_Config.SliderSize.Big)
            If vbig = slid.EffectiveDefault(WM_Config.SliderSize.Big) Then Continue For

            For Each destino In toggles
                Dim tgt As Slider_class = Nothing
                If porNombre.TryGetValue(destino, tgt) Then tgt.ZapToggleFlipped = Not tgt.ZapToggleFlipped
            Next
        Next
    End Sub

    ''' <summary>
    ''' Valor que le corresponde a un slider para un peso, con el preset aplicado.
    '''
    ''' ⭐ MODELO CANÓNICO, replica de <c>PresetCollection</c> (SliderPresets.cpp). Un preset NO
    ''' es una lista de entradas: por slider son DOS CAMPOS, <c>big</c> y <c>small</c>, sembrados con
    ''' el centinela <c>-10000</c>. Cada <c>&lt;SetSlider&gt;</c> PISA el campo que le toca
    ''' (<c>SetSliderPreset</c>) ⇒ gana la ÚLTIMA entrada del archivo, y
    ''' <c>size="both"</c> pisa los DOS (<c>s = b = o</c>). Al resolver,
    ''' <c>GetBigPreset</c>/<c>GetSmallPreset</c> devuelven false si el campo quedó en el centinela, y
    ''' el llamador cae al default del propio slider.
    '''
    ''' ⛔ Tres divergencias MEDIDAS que esto corrige, todas preexistentes:
    ''' <list type="number">
    ''' <item>La rama de FO4 resolvía con <c>FirstOrDefault</c> ⇒ ganaba la PRIMERA entrada, y además
    '''   prefería <c>Default</c> sobre <c>Big</c>. Con el preset `Manolo` del usuario (53 sliders con
    '''   <c>default</c> ≠ <c>big</c>) eso movía <b>14.168 de 22.708 vértices</b> respecto de lo que
    '''   construye BodySlide.</item>
    ''' <item><c>both</c>/<c>Default</c> no llegaba al peso SMALL: el canónico hace <c>s = b = o</c>.</item>
    ''' <item>El <c>OrderBy(Size)</c> rompía el orden de documento, que es justo lo que decide el
    '''   desempate. El pliegue va en el orden en que están en el archivo.</item>
    ''' </list>
    ''' </summary>
    Private Shared Function ResolvePresetValue(slid As Slider_class, plegado As Dictionary(Of String, ParDePreset),
                                               Weight As WM_Config.SliderSize) As Single
        Dim result As Single = slid.EffectiveDefault(Weight)
        If IsNothing(plegado) Then Return result

        Dim par As ParDePreset = Nothing
        If Not plegado.TryGetValue(slid.Nombre, par) Then Return result
        Dim vBig As Single = par.Big
        Dim vSmall As Single = par.Small

        ' El pase de peso Small lee el campo small; todo lo demás (Big y Default) lee el big — que es
        ' lo que hace BodySlide cuando no hay GenWeights: usa `vbig`/`defBigValue` y `vsmall` sólo
        ' existe dentro de `if (currentSet.GenWeights())` (BodySlideApp.cpp).
        If Weight = WM_Config.SliderSize.Small Then
            If Not Single.IsNaN(vSmall) Then result = vSmall
        Else
            If Not Single.IsNaN(vBig) Then result = vBig
        End If
        Return result
    End Function
    Public ReadOnly Property HasPhysics As Boolean
        Get
            ' SSE can have BSClothExtraData (vanilla Havok) AND/OR sidecar HDT-SMP XML
            If Not String.IsNullOrEmpty(PhysicsXmlContent) Then Return True
            Return Me.Shapes.Any(Function(pf) pf.HasPhysics)
        End Get
    End Property

    Sub New(ByRef el As XmlNode, ByRef OSP As OSP_Project_Class)
        Nodo = el
        ParentOSP = OSP
        Lee_SlidersAndShapes()
    End Sub
    Sub New(ByRef OSP As OSP_Project_Class)
        Try
            ParentOSP = OSP
            Dim sliderSetNode As XmlElement = OSP.xml.CreateElement("SliderSet")
            sliderSetNode.SetAttribute("name", "Unknown")

            ' Crear y agregar <DataFolder>
            Dim dataFolderNode As XmlElement = OSP.xml.CreateElement("DataFolder")
            dataFolderNode.InnerText = "Unknown"
            sliderSetNode.AppendChild(dataFolderNode)

            ' Crear y agregar <SourceFile>
            Dim sourceFileNode As XmlElement = OSP.xml.CreateElement("SourceFile")
            sourceFileNode.InnerText = "Unknown.nif"
            sliderSetNode.AppendChild(sourceFileNode)

            ' Crear y agregar <OutputPath>
            Dim outputPathNode As XmlElement = OSP.xml.CreateElement("OutputPath")
            outputPathNode.InnerText = "Meshes\Unknown"
            sliderSetNode.AppendChild(outputPathNode)

            ' Crear y agregar <OutputFile> con atributos
            Dim outputFileNode As XmlElement = OSP.xml.CreateElement("OutputFile")
            outputFileNode.SetAttribute("GenWeights", "false")
            outputFileNode.SetAttribute("PreventMorphFile", "false")
            outputFileNode.SetAttribute("KeepZappedShapes", "false")
            outputFileNode.InnerText = "Unknown"
            sliderSetNode.AppendChild(outputFileNode)
            Nodo = sliderSetNode
            OSP.xml.DocumentElement.AppendChild(sliderSetNode)
            ' Sembrado SERIAL de la cache de GenWeights. Este ctor arma el XML a mano y NO pasa por
            ' Lee_SlidersAndShapes, que es donde se siembra en el resto de los caminos: dejarla fria
            ' aca hacia que la primera lectura pudiera caer dentro de un Parallel.ForEach, con N hilos
            ' entrando juntos al SelectNodes del XmlDocument compartido — la carrera que la cache
            ' existe para evitar.
            Dim _seedGenWeights = GenWeights

        Catch ex As Exception
            MsgBox("Error Creating Sliderset", "Error")
        End Try
    End Sub

    Sub Reload(DeepAnalize As Boolean, Optional context As ProjectLoadContext = Nothing)
        Unreadable_NIF = False
        Unreadable_Project = False
        Me.ParentOSP.Reload(DeepAnalize, context)
    End Sub
    Sub Reload(el As XmlNode)
        Clear()
        Nodo = el
        Lee_SlidersAndShapes()
    End Sub
    Sub Clear()
        UnloadShapeData(True)
        Shapes.Clear()
        Sliders.Clear()
        InvalidateAllLookupCaches()
    End Sub

    ''' <summary>
    ''' Sube cada vez que se RECONSTRUYE la lista de <c>Slider_class</c>. Es lo que permite a un
    ''' consumidor saber que su estado derivado quedo viejo aunque el objeto <c>SliderSet_Class</c> sea
    ''' el mismo.
    ''' ⛔ Hace falta porque <c>Current_Setting</c> y <c>Zap_Setting_Big</c> viven en los
    ''' <c>Slider_class</c> y sólo los escribe <c>SetPreset</c>: tras un reload vuelven a 0, y un
    ''' consumidor que decida "no cambio nada" por identidad de referencia (el
    ''' <c>skipPresetApply</c> del render) se saltearia el <c>SetPreset</c> y aplicaria TODOS los zaps
    ''' con peso 0 — shapes que reaparecen, en silencio.
    ''' </summary>
    Public ReadOnly Property SlidersVersion As Integer
        Get
            Return _slidersVersion
        End Get
    End Property
    Private _slidersVersion As Integer = 0

    ''' <summary>Sube <see cref="SlidersVersion"/> cuando la lista de sliders se MUTA sin pasar por
    ''' <see cref="Lee_SlidersAndShapes"/> (altas/bajas puntuales: merge de proyectos, agregar o quitar
    ''' un zap desde el editor, crear desde NIF). Un slider recien agregado llega con
    ''' <c>Current_Setting</c> sin resolver, asi que el consumidor tiene que re-resolver igual.</summary>
    Public Sub NotifySlidersChanged()
        _slidersVersion += 1
    End Sub

    ''' <summary>
    ''' Dos o más <c>&lt;Slider&gt;</c> con el MISMO <c>name</c> son UNO solo, con la unión de sus
    ''' <c>&lt;Data&gt;</c>. Es la ley del canónico (SliderSet.cpp): al encontrar un homónimo
    ''' fusiona sus dataFiles en el que ya estaba y NO agrega un segundo slider — sus atributos
    ''' (<c>default</c>, <c>zap</c>, <c>invert</c>…) se descartan, gana el primero.
    '''
    ''' ⛔ Sin esto WM no construía distinto: RECHAZABA EL PROYECTO ENTERO. La validación de
    ''' <c>(nombre de Data + nombre de Slider)</c> únicos tiraba "Duplicated Slider Data" y el
    ''' sliderSet quedaba <c>Unreadable_NIF</c>. Está exhibido en el disco: los 4 sliderSets de
    ''' <c>KS Hairdos SMP (TBD).osp</c> traen entre 11 y 21 sliders duplicados cada uno, y BodySlide
    ''' los construye sin chistar.
    '''
    ''' Del homónimo sólo se toman los <c>&lt;Data&gt;</c> cuyo <c>target</c> el primero todavía no
    ''' cubre. No es una simplificación: el canónico los apila todos, pero después resuelve con
    ''' <c>TargetDataName</c> (SliderData.h), que devuelve el PRIMERO de ese target ⇒ los
    ''' repetidos le quedan muertos. Quedándonos con el mismo conjunto efectivo, la validación de
    ''' duplicados sigue sirviendo para los archivos de verdad rotos.
    ''' Comparación ordinal en los dos ejes: el canónico usa <c>==</c> de <c>std::string</c>.
    ''' </summary>
    Private Shared Function FusionaSlidersHomonimos(leidos As List(Of Slider_class)) As List(Of Slider_class)
        Dim primeroPorNombre As New Dictionary(Of String, Slider_class)(StringComparer.Ordinal)
        Dim salida As New List(Of Slider_class)(leidos.Count)
        For Each s In leidos
            Dim primero As Slider_class = Nothing
            If Not primeroPorNombre.TryGetValue(s.Nombre, primero) Then
                primeroPorNombre(s.Nombre) = s
                salida.Add(s)
                Continue For
            End If
            primero.Repetidos.Add(s)
            For Each d In s.Datas.ToList()
                ' Ya cubierto por TARGET: el canonico resuelve con TargetDataName, que devuelve el
                ' PRIMER dataFile de ese target, asi que un segundo para el mismo target le queda muerto.
                If primero.Datas.Any(Function(x) String.Equals(x.Target, d.Target, StringComparison.Ordinal)) Then Continue For
                ' ⛔ Y tampoco puede repetirse el NOMBRE dentro del slider fusionado. La validacion de
                ' carga exige (nombre de Data + nombre de Slider) unicos, asi que meter dos <Data>
                ' homonimos —aunque apunten a targets distintos— tira "Duplicated Slider Data" y deja
                ' el proyecto ILEGIBLE. MEDIDO: eso rompia 5 .osp de SSE (COR - CBBE SE y los 4 addons
                ' SoS/TNG de UBE) que antes cargaban. El canonico tampoco los distingue: su
                ' DataFileName busca por dataName y devuelve el primero.
                If primero.Datas.Any(Function(x) String.Equals(x.Nombre, d.Nombre, StringComparison.OrdinalIgnoreCase)) Then Continue For
                s.Datas.Remove(d)
                d.ParentSlider = primero
                primero.Datas.Add(d)
            Next
        Next
        Return salida
    End Function

    ''' <summary>Estado de un sliderSet ANTES de una operación que lo muta en memoria y recién al final
    ''' guarda. Lo consume <see cref="RestaurarDesde"/>. Ver ahí por qué el NIF no está acá adentro.</summary>
    Friend Class InstantaneaDeMerge
        Friend NodoPrevio As XmlNode
        Friend Altura As Double
        Friend Autorada As Boolean
        Friend Physics As String
        Friend NifBytes As Byte()
        Friend BloquesLocales As List(Of OSD_Block_Class)
        Friend BloquesExternos As List(Of OSD_Block_Class)
    End Class

    ''' <summary>⛔⛔ LA PUERTA DE ENTRADA DEL ROLLBACK EN MEMORIA. Se toma en el BORDE de la operación —una
    ''' sola vez, antes de la primera mutación— y no por ítem: un undo dirigido deja fuera en silencio a la
    ''' mutación que alguien agregue mañana, que es justo como nació este defecto (el único undo que había
    ''' cubría los tacones y nada más).
    '''
    ''' <para><b>TODO EL ESTADO ENTRA ACÁ, Y NO SE LEE NADA DEL DISCO PARA RESTAURAR.</b> Ese fue el
    ''' segundo intento y lo tumbó una medición: la causa típica del fallo es justamente que el destino no
    ''' se puede escribir —bloqueado por otro proceso—, y en ese estado tampoco se puede RELEER. MEDIDO con
    ''' el <c>.osd</c> bloqueado: la recarga dejaba la madre con <c>NIF.shapes = 0</c> y
    ''' <c>ShapeDataLoaded = False</c>, o sea que el rollback rompía al ítem siguiente del bucle en vez de
    ''' salvarlo. Un mecanismo de recuperación no puede depender del recurso cuya falla lo disparó.</para>
    '''
    ''' <para><b>El costo, medido sobre el proyecto más pesado del corpus</b>
    ''' (<c>UBE SE 2.0 Release Preview (Penis)</c>, NIF de 9.199.634 B): clonar el <c>Nodo</c> XML
    ''' <b>0,92 ms</b>; serializar el NIF a memoria <b>607 ms</b>. La referencia justa NO es escribir esos
    ''' bytes al disco (2,9 ms — eso es un memcpy al caché del SO, no reconstruye la estructura) sino
    ''' <b>CARGAR</b> un NIF de ese tamaño: <b>486 ms</b>, y <c>Merge_Proyecto</c> carga el source en CADA
    ''' iteración. La instantánea completa sale <b>x1,25</b> de esa operación que el merge ya paga — del
    ''' orden del flujo, no un costo nuevo de otra magnitud.</para></summary>
    ''' <param name="normalizar">False = el NIF vivo no cambia al fotografiarlo (<c>Save_To_Bytes_Manolo</c>): para quien puede terminar sin tocar el proyecto.</param>
    Friend Function TomarInstantanea(Optional normalizar As Boolean = True) As InstantaneaDeMerge
        Dim inst As New InstantaneaDeMerge With {
            .NodoPrevio = Nodo.CloneNode(True),
            .Altura = HighHeelHeight,
            .Autorada = HighHeelAuthored,
            .Physics = PhysicsXmlContent}
        ' Los bloques OSD se copian por REFERENCIA a una lista nueva: el merge AGREGA bloques
        ' (`Clone_block`) y no modifica los que ya estaban, así que basta con recordar cuáles había.
        If OSDContent_Local IsNot Nothing AndAlso OSDContent_Local.Blocks IsNot Nothing Then
            inst.BloquesLocales = New List(Of OSD_Block_Class)(OSDContent_Local.Blocks)
        End If
        If OSDContent_External IsNot Nothing AndAlso OSDContent_External.Blocks IsNot Nothing Then
            inst.BloquesExternos = New List(Of OSD_Block_Class)(OSDContent_External.Blocks)
        End If
        ' El NIF es lo caro y por eso está justificado arriba con la medición.
        Try
            If NIFContent IsNot Nothing AndAlso NIFContent.Blocks IsNot Nothing Then
                inst.NifBytes = NIFContent.Save_To_Bytes_Manolo(normalizar)
            End If
        Catch ex As Exception
            ' Sin bytes del NIF la restauración deja la geometría como esté y lo DICE: es peor callarlo.
            Dim m = ex.Message
            Logger.LogLazy(Function() $"[MERGE] no pude fotografiar el NIF de la madre antes del merge: {m}")
        End Try
        Return inst
    End Function

    ''' <summary>Devuelve el sliderSet al estado de <paramref name="inst"/>, EN EL MISMO OBJETO — el
    ''' llamador (<c>Merge_Part</c>) conserva su referencia entre iteraciones del bucle, así que crear uno
    ''' nuevo no serviría de nada.
    ''' <para>El XML vuelve del clon y <c>Lee_SlidersAndShapes</c> reconstruye <c>Shapes</c>,
    ''' <c>Sliders</c> y sus <c>Datas</c> desde él: eso cubre de una vez los shapes y sliders agregados, los
    ''' datas nuevos y las mutaciones que <c>Make_Sliders_Local</c> hace sobre los datas que ya estaban.
    ''' El NIF y los bloques OSD se sueltan con <c>UnloadShapeData</c> para que la próxima carga los relea
    ''' del disco ya restaurado.</para>
    ''' <para>⛔ NO TIRA. Se la llama desde un <c>Finally</c> mientras puede haber una excepción original en
    ''' vuelo, y una excepción acá la reemplazaría —el usuario perdería la causa real—. Misma ley que el
    ''' <c>Dispose</c> del lote.</para></summary>
    ''' <returns>False: no se pudo, y el proyecto quedó a medias.</returns>
    Friend Function RestaurarDesde(inst As InstantaneaDeMerge) As Boolean
        If inst Is Nothing Then Return False
        Try
            WM_RenderExtensions.ReleaseViewsOf(Me)
            ' Una copia del nodo guardado: la instantanea puede servir mas de una vez. El del editor es un clon que no cuelga del documento hasta que se guarda: tambien vuelve.
            Dim previo = inst.NodoPrevio?.CloneNode(True)
            If WM_RenderExtensions.GateMutantOn("layering-restore-fails") Then Throw New InvalidOperationException("the gate's failure")
            If WM_RenderExtensions.GateMutantOn("restore-attached-only") AndAlso Nodo.ParentNode Is Nothing Then previo = Nothing
            If previo IsNot Nothing Then
                Nodo.ParentNode?.ReplaceChild(previo, Nodo)
                Nodo = previo
            End If
            Lee_SlidersAndShapes()
            InvalidateAllLookupCaches()

            ' Los bloques que el merge AGREGÓ salen; los que ya estaban quedan intactos (misma instancia).
            If inst.BloquesLocales IsNot Nothing AndAlso OSDContent_Local IsNot Nothing Then
                OSDContent_Local.Blocks = New List(Of OSD_Block_Class)(inst.BloquesLocales)
            End If
            If inst.BloquesExternos IsNot Nothing AndAlso OSDContent_External IsNot Nothing Then
                OSDContent_External.Blocks = New List(Of OSD_Block_Class)(inst.BloquesExternos)
            End If

            ' ⛔ LA GEOMETRIA VUELVE DE LOS BYTES, NO DEL DISCO. Ver el porqué en `TomarInstantanea`: con el
            ' destino bloqueado —la causa típica del fallo— releer del disco no funciona y dejaba la madre
            ' con el NIF vacío, rompiendo al ítem siguiente del bucle.
            If inst.NifBytes IsNot Nothing Then
                Dim nuevo As New Nifcontent_Class_Manolo()
                nuevo.Load_Manolo(inst.NifBytes)
                SoltarBloques()
                NIFContent = nuevo
            End If

            ' ⛔ VAN DESPUES de tocar el NIF: `UnloadShapeData` —que este camino ya no llama, justamente por
            ' esto— pisaba `HighHeelHeight`, `HighHeelAuthored` y `PhysicsXmlContent`. El orden importa.
            HighHeelHeight = inst.Altura
            HighHeelAuthored = inst.Autorada
            PhysicsXmlContent = inst.Physics
            InvalidateAllLookupCaches()
            ' La madre sigue CARGADA: no se la descarga en ningún momento, así que el próximo
            ' `Merge_Proyecto` del bucle la encuentra usable.
            ShapeDataLoaded = True
            SetAsideUntakenShapes()
            Return True
        Catch ex As Exception
            Dim m = ex.Message
            Logger.LogLazy(Function() $"[MERGE] no pude restaurar la madre en memoria tras un merge fallido: {m}")
            Return False
        End Try
    End Function

    Public Sub Lee_SlidersAndShapes()
        _slidersVersion += 1
        ' Invalidar ANTES de leer: `Reload(el As XmlNode)` reapunta Nodo a un XmlDocument recien
        ' parseado del disco, y sin esto el objeto se quedaba con el GenWeights del archivo VIEJO.
        ' Lo dispara el flujo "editar en Outfit Studio y recargar": si el usuario cambia ahi
        ' `Create weight sliders`, WM emitia _0/_1 de mas o de menos y, peor, Default_Setting leia
        ' `big`/`small` en un .osp que ya solo tiene `default` ⇒ TODOS los defaults en 0.
        _genWeightsCache = 0
        Shapes = Nodo.SelectNodes("Shape").Cast(Of XmlNode)().Select(Function(shap) New Shape_class(shap, Me)).ToList
        UntakenShapes.Clear()
        SetAsideUntakenShapes()
        Sliders = FusionaSlidersHomonimos(
            Nodo.SelectNodes("Slider").Cast(Of XmlNode)().Select(Function(slid) New Slider_class(slid, Me)).ToList)
        LastProjectFileSignature = GetProjectFileSignature()
        InvalidateMetadataLookupCache()
        ' Sembrado SERIAL de la cache. Este metodo es el unico punto por el que un sliderset queda
        ' utilizable, y corre siempre fuera de los Parallel.ForEach: dejar la cache fria dejaba a N
        ' hilos entrando juntos al SelectNodes del XmlDocument compartido.
        Dim _seed = GenWeights
    End Sub
    ''' <summary>Resuelve el HH del proyecto en DOS niveles:
    '''  1) AUTORIZADO — el sidecar .hht del proyecto (canónico, y el path histórico como fallback).
    '''     Si existe, es la verdad, INCLUIDO "Height=0": así un proyecto puede afirmar "no tiene
    '''     tacones" en vez de volver a caer en la autodetección en cada carga.
    '''  2) DETECCIÓN (import de lo que trajo el mod) — lo que el plugin del juego lee para la malla que construye el proyecto.</summary>
    ''' <param name="nif">The NIF to detect from; Nothing = the project's own (NIFContent).</param>
    Public Sub ReadhighHeel(Optional nif As Nifcontent_Class_Manolo = Nothing)
        Dim v As Double
        HighHeelAuthored = LeerSidecarDeTacones(v)
        HighHeelHeight = If(HighHeelAuthored, v, DetectHighHeel(If(nif, NIFContent)))
    End Sub
    ''' <summary>Import automático desde lo que trajo el mod, con la ley única de las dos apps (<see cref="HighHeels.ForInstalledMesh"/>).
    ''' SSE: el HH_OFFSET del NIF FUENTE. FO4: lo que HHS lee para la malla de salida —json, extra data del NIF (el fuente, que es
    ''' el que se construye), .txt de al lado y .txt de la carpeta del plugin—.
    ''' <para>El .txt de al lado está en el path de salida: puede ser el que shipeó el mod o el que escribió WM. Es un IMPORT, y sólo se
    ''' consulta cuando el proyecto NO tiene sidecar: un 0 explícito se escribe como "Height=0" y gana antes de llegar acá, así que
    ''' no puede resucitar.</para>
    ''' <para>Límite: si el juego toma la altura de un json o de la extra data, el .txt que escribe el build no la cambia.</para></summary>
    Private Function DetectHighHeel(nif As Nifcontent_Class_Manolo) As Double
        ' without the game's Data set there is no installed mesh: the key is empty. Skyrim SE reads the NIF, which needs no key; in Fallout 4 the law gives 0 without looking at the NIF
        Dim data = Directorios.Fallout4data
        Return HighHeels.ForInstalledMesh(If(String.IsNullOrEmpty(data), "", IO.Path.GetRelativePath(data, OutputFullPathBase & ".nif")), nif)
    End Function
    ''' <summary>
    ''' ¿Este sliderSet se construye en DOS pesos (<c>_0</c>/<c>_1</c>) o en uno solo?
    '''
    ''' ⛔ NO se gatea por juego. Antes había un <c>If Game = Fallout4 Then Return False</c> delante,
    ''' y es una divergencia: el canónico no consulta el juego en ninguna parte de esta decisión —
    ''' <c>GenWeights()</c> devuelve el campo del archivo y nada más.
    ''' MEDIDO contra el binario de BodySlide de FO4, mismo sliderSet en tres variantes:
    '''   <c>GenWeights="false"</c> ⇒ 1 archivo · <c>"true"</c> ⇒ <c>_0</c> y <c>_1</c> ·
    '''   <b>atributo AUSENTE ⇒ también <c>_0</c> y <c>_1</c></b> (el parser lo toma TRUE por defecto).
    ''' Y no es sólo el nombre del archivo: el pase small usa <c>defSmallValue</c> y gatea los clamps
    ''' por ése.
    '''
    ''' ⚠️ Sobre el corpus del disco el cambio es INERTE: los <b>3.560</b> sliderSets de FO4 traen
    ''' <c>GenWeights="false"</c> explícito — ninguno ausente, ninguno true. Sólo cambia el resultado
    ''' de un <c>.osp</c> hecho a mano o de terceros que omita el atributo o lo ponga en true, que es
    ''' justo el caso donde antes WM emitía un artefacto distinto del que emite BodySlide.
    ''' </summary>
    Public Function Multisize() As Boolean
        If WM_Config.Current.Settings_Build.IgnoreWeightsFlags = False Then Return Me.GenWeights
        Return WM_Config.Current.Settings_Build.ForceWeights
    End Function

    ''' <summary>Emite el HH en los artefactos de SALIDA del build. Ley game-gated:
    '''  • FO4 → sidecar "&lt;salida&gt;.txt" de HHS, junto al mesh.
    '''  • SSE → NiFloatExtraData "HH_OFFSET" DENTRO del NIF de salida, UNO solo (el motor toma el
    '''    primero del recorrido; con dos, la otra ruta de skee aplica el último → ambiguo) y en
    '''    TODOS los tamaños, porque el juego sólo ve el archivo que eligió para ese peso.
    ''' DESTRUIR (borrar el .txt, arrancar un HH_OFFSET heredado del NIF fuente) exige SaveHHS o
    ''' DeleteUnbuilt: con las dos apagadas WM no gestiona tacones y no toca datos que no escribió
    ''' — para un proyecto adoptado, ese artefacto es del mod.
    ''' NifSource = NIF en memoria del build interno (lo graba el caller); Nothing = ir a disco.
    ''' Devuelve True si quedó emitido, False si quedó limpio, Nothing si no se tocó nada.</summary>
    Public Function SaveHighHeelBuild(Optional NifSource As Nifcontent_Class_Manolo = Nothing) As Boolean?
        Dim manage As Boolean = WM_Config.Current.Settings_Build.SaveHHS
        Dim mayDestroy As Boolean = manage OrElse WM_Config.Current.Settings_Build.DeleteUnbuilt

        Select Case Config_App.Current.Game
            Case Config_App.Game_Enum.Fallout4
                Dim hhfile As String = OutputFullPathBase & ".txt"
                If HighHeelHeight = 0 Then
                    If mayDestroy = False Then Return Nothing
                    If IO.File.Exists(hhfile) Then IO.File.Delete(hhfile)
                    RegisterBuiltHHFile(hhfile, False)
                    Return False
                End If
                If manage = False Then Return Nothing
                ' ⛔ NO `IO.File.CreateText`: pide CREATE_ALWAYS, y CREATE_ALWAYS sobre un destino con
                ' FILE_ATTRIBUTE_HIDDEN da ACCESS_DENIED (lo deja OneDrive, lo dejan los
                ' desempaquetadores). La ley y su porqué viven en Ba2_Bsa_Library\EscrituraEnElLugar.vb.
                ' Va por `Escribir` (sin copia): es SALIDA DE BUILD y se regenera en la corrida siguiente.
                ' conBom:=False = lo que emitía File.CreateText (UTF8NoBOM). El lector es HHS.
                EscribirTextoUtf8(hhfile, "Height=" + HighHeelHeight.ToString(System.Globalization.CultureInfo.InvariantCulture) & vbCrLf, conCopia:=False, conBom:=False)
                RegisterBuiltHHFile(hhfile, True)
                Return True

            Case Config_App.Game_Enum.Skyrim
                ' Build interno: hay UN NIF en memoria y lo graba el caller.
                If Not IsNothing(NifSource) Then Return SyncHHOffsetInNif(NifSource, manage, mayDestroy)

                ' Build con el motor de BodySlide: recorrer los NIF de salida REALES. Antes el strip
                ' se hacía en memoria y el Save_As vivía DENTRO de la rama de inyección, así que
                ' poner el proyecto en 0 no sacaba nunca el HH_OFFSET del mesh construido.
                Dim result As Boolean? = Nothing
                For sizecount As Integer = 0 To CInt(IIf(Multisize(), 1, 0))
                    Dim fil As String = OutputFullPathBase & If(Multisize(), "_" & sizecount.ToString, "") & ".nif"
                    If IO.File.Exists(fil) = False Then Continue For
                    Dim NIF As New Nifcontent_Class_Manolo
                    NIF.Load(fil)
                    Dim applied = SyncHHOffsetInNif(NIF, manage, mayDestroy)
                    If applied.HasValue Then
                        ' Con copia: este NIF lo construyo BODYSLIDE, no nuestro motor, asi que si la
                        ' reescritura se corta no lo podemos regenerar.
                        NIF.Save_As_Manolo_ConCopia(fil, True)
                        result = applied
                    End If
                Next
                Return result
        End Select
        Return Nothing
    End Function

    ''' <summary>Deja el NIF con EXACTAMENTE el HH del proyecto: strip primero (raíz y shapes) y una
    ''' sola inyección. Nothing = no hubo nada que cambiar, así que el caller no re-graba.</summary>
    Private Function SyncHHOffsetInNif(NIF As Nifcontent_Class_Manolo, manage As Boolean, mayDestroy As Boolean) As Boolean?
        If IsNothing(NIF) Then Return Nothing
        ' <> 0 y no > 0: un offset negativo también se emite. FO4 ya lo hacía y SSE lo descartaba en
        ' silencio, así que el mismo proyecto salía distinto según el juego.
        Dim wants As Boolean = manage AndAlso HighHeelHeight <> 0
        If wants = False AndAlso mayDestroy = False Then Return Nothing

        Dim removed As Boolean = RemoveHHOffsetFromNif(NIF)
        If wants = False Then
            If removed = False Then Return Nothing
            NIF.RemoveUnreferencedBlocks()
            Return False
        End If

        For Each firs In NIF.GetShapes
            If IsNothing(firs) Then Continue For
            Try
                Dim triExtraData As New NiFloatExtraData()
                triExtraData.Name = New NiStringRef("HH_OFFSET")
                triExtraData.FloatData = CSng(HighHeelHeight)
                Dim extraDataId As UInteger = NIF.AddBlock(triExtraData)
                firs.ExtraDataList.AddBlockRef(extraDataId)
                If removed Then NIF.RemoveUnreferencedBlocks()
                Return True
            Catch ex As Exception
#If DEBUG Then
                Debugger.Break()
#End If
            End Try
        Next
        If removed Then
            NIF.RemoveUnreferencedBlocks()
            Return False
        End If
        Return Nothing
    End Function

    ''' <summary>Quita TODOS los HH_OFFSET del NIF, incluido el de la RAÍZ: el strip viejo sólo
    ''' miraba shapes, así que un HH_OFFSET en la raíz sobrevivía y — siendo el primero del
    ''' recorrido — era justamente el que ganaba en el motor. Dos pasadas: primero se juntan las
    ''' víctimas y después se borran los bloques por objeto; <c>RemoveBlock</c> suelta la referencia
    ''' correcta de cada lista y renumera el resto. ⛔ Nada de <c>RemoveBlockRef</c>: borra por POSICIÓN,
    ''' no por índice de bloque, y soltaba OTRO extra data que después se borraba
    ''' (Tools\ExtraDataUnlinkGate: MScoat.nif perdía la tela). El nombre se compara como el juego (auditoría r3 de S6, au-25: el pool
    ''' no distingue mayúsculas), con el dueño Nifcontent_Class_Manolo.MismoNombreDeExtraData: un «hh_offset» viejo también se va.</summary>
    Private Function RemoveHHOffsetFromNif(NIF As Nifcontent_Class_Manolo) As Boolean
        Dim victims As New List(Of NiFloatExtraData)
        Dim root = NIF.GetRootNode()
        If Not IsNothing(root) AndAlso Not IsNothing(root.ExtraDataList) Then
            For Each edr In root.ExtraDataList.References.ToList
                Dim ed = TryCast(NIF.Blocks(edr.Index), NiFloatExtraData)
                If Not IsNothing(ed) AndAlso Nifcontent_Class_Manolo.MismoNombreDeExtraData(ed.Name?.String, "HH_OFFSET") Then
                    victims.Add(ed)
                End If
            Next
        End If
        For Each shap In NIF.GetShapes.ToList
            If IsNothing(shap) OrElse IsNothing(shap.ExtraDataList) Then Continue For
            For Each edr In shap.ExtraDataList.References.ToList
                Dim ed = TryCast(NIF.Blocks(edr.Index), NiFloatExtraData)
                If Not IsNothing(ed) AndAlso Nifcontent_Class_Manolo.MismoNombreDeExtraData(ed.Name?.String, "HH_OFFSET") Then
                    victims.Add(ed)
                End If
            Next
        Next
        For Each ed In victims
            NIF.RemoveBlock(ed)
        Next
        Return victims.Count > 0
    End Function

    ''' <summary>Alta/baja del .txt de HHS en el diccionario de archivos. Vivía en el caller, así que
    ''' el build con el motor de BodySlide — que ignora el resultado de la función — nunca lo
    ''' actualizaba y el diccionario quedaba mintiendo sobre un archivo que sí existía.</summary>
    Private Sub RegisterBuiltHHFile(hhfile As String, exists As Boolean)
        Try
            Dim rel As String = IO.Path.GetRelativePath(Directorios.Fallout4data, hhfile).Correct_Path_Separator
            If exists Then
                FilesDictionary_class.AddOrUpdateDictionaryEntry(rel, New FilesDictionary_class.File_Location With {
                    .BA2File = "", .Index = -1, .FullPath = rel, .FileDate = Date.Now})
            Else
                FilesDictionary_class.RemoveLooseEntry(rel)
            End If
        Catch
        End Try
    End Sub
    ''' <summary>Persiste la INTENCIÓN en el sidecar del proyecto. Un 0 AUTORIZADO se ESCRIBE
    ''' ("Height=0"): antes el 0 se codificaba borrando el archivo y, como la ausencia de sidecar
    ''' significa "autodetectá", el 0 se auto-destruía en la recarga siguiente (los tacones volvían
    ''' del .txt del build en FO4 y del HH_OFFSET del NIF fuente en SSE). Sin autorizar se borra el
    ''' sidecar y vuelve a mandar la detección. Consolida en el path canónico: si quedaba uno en el
    ''' path histórico se elimina, para no tener dos verdades.</summary>
    Public Sub SaveHighHeel(filename As String, Overwrite As Boolean,
                            Optional lote As BSA_BA2_Library_DLL.EscrituraEnElLugar.LoteConCopias = Nothing)
        If IO.File.Exists(filename) AndAlso Overwrite = False Then Throw New Exception("High heels sidecar already exists: " & filename)
        If HighHeelAuthored = False Then
            ' ⛔ Etapa del lote: ver BorrarDelLote. Este borrado es el que corre cuando el proyecto
            ' dejo de tener tacones, y sin respaldo no habia forma de volver atras.
            BSA_BA2_Library_DLL.EscrituraEnElLugar.BorrarDelLote(filename, lote)
        Else
            ' ⛔ CON COPIA: el .hht es DATO DEL USUARIO — es la INTENCIÓN que este mismo docstring dice
            ' que hay que persistir, y no se regenera (si se pierde, la carga siguiente vuelve a
            ' autodetectar y la intención del usuario desaparece). Y no puede ir por CreateText:
            ' CREATE_ALWAYS sobre un destino OCULTO da ACCESS_DENIED. Ver
            ' Ba2_Bsa_Library\EscrituraEnElLugar.vb.
            ' conBom:=False = lo que emitía File.CreateText (UTF8NoBOM). Lo lee el propio WM.
            EscribirTextoUtf8(filename, "Height=" + HighHeelHeight.ToString(System.Globalization.CultureInfo.InvariantCulture) & vbCrLf, conCopia:=True, conBom:=False, lote:=lote)
        End If

        Dim legacy As String = HighHeelSidecarLegacyPath
        ' ⛔ El `.hht` LEGACY tambien es un borrado con vuelta: es un archivo del usuario que la app no
        ' produjo y no puede rehacer.
        If legacy.Length > 0 AndAlso legacy.Equals(filename, StringComparison.OrdinalIgnoreCase) = False Then BSA_BA2_Library_DLL.EscrituraEnElLugar.BorrarDelLote(legacy, lote)
    End Sub

    ''' <returns>False si no pudo renombrar. ⛔ EL LLAMADOR TIENE QUE MIRARLO: si esto sale sin renombrar,
    ''' el target sigue apuntando al DataFolder/SourceFile del ORIGEN, y el `Save_Shapedatas` que viene
    ''' despues PISA LOS ARCHIVOS DEL PROYECTO FUENTE con el clon ya mutado — sin diálogo si el usuario
    ''' tiene marcado "Overwrite data files".</returns>
    Public Function Update_Names(Nombre As String, Pack As String, Optional context As ProjectLoadContext = Nothing) As Boolean
        ' Carga OSD y NIF
        If OSP_Project_Class.Load_and_Check_Shapedata(Me, If(context, ProjectLoadContext.CreateInteractive())) = False Then Return False

        ' ⛔⛔ EL DESTINO SE VALIDA **ANTES** DE MUTAR NADA. Devolver Boolean no alcanzaba: las tres
        ' asignaciones de abajo corren y RECIEN despues `CreateDirectory` puede tirar
        ' (ArgumentException por un caracter invalido en el nombre que tipeo el usuario,
        ' PathTooLongException, UnauthorizedAccessException si el ShapedataRoot esta en un disco ausente
        ' o de solo lectura). Esa excepcion NO es False: se saltea el `If Not Update_Names(...)` de los dos
        ' llamadores, que ademas no tienen Try, y deja el proyecto renombrado, en SliderSets y en el DOM,
        ' sin ningun undo — exactamente el fantasma que esto existe para cerrar.
        Dim New_Nif_Probe As String
        Try
            New_Nif_Probe = IO.Path.Combine(IO.Path.Combine(Directorios.ShapedataRoot, Pack), Nombre + ".nif")
            Dim dirDestino = IO.Path.GetDirectoryName(New_Nif_Probe)
            If String.IsNullOrEmpty(dirDestino) Then Return False
            If IO.Directory.Exists(dirDestino) = False Then IO.Directory.CreateDirectory(dirDestino)
        Catch ex As Exception
            Dim mu = ex.GetType().Name & ": " & ex.Message
            Logger.LogLazy(Function() $"[WM] Update_Names no pudo preparar el destino, no se renombra nada: {mu}")
            Return False
        End Try

        Me.Nombre = Nombre
        Me.DataFolderValue = Pack.ToString
        Me.SourceFileValue = Nombre + ".nif"
        Dim New_Nif = New_Nif_Probe
        ' ChangeExtension, no Replace: es el mismo destino que después calcula LocalOsdFullPath sobre
        ' el SourceFileFullPath ya renombrado. Con Replace, un Pack o un Nombre que contuviera ".nif"
        ' daba dos strings distintos y el .osp quedaba apuntando a un archivo inexistente.
        Dim New_Osd = IO.Path.ChangeExtension(New_Nif, ".osd")
        ' (el directorio destino ya se creo arriba, antes de mutar el objeto)


        ' Reemplaza Data OSD References.
        ' TODOS los <Data> locales, no sólo los que coincidían con el "osd viejo". El proyecto
        ' renombrado se guarda con Save_Shapedatas, que escribe UN solo .osd con TODOS los bloques
        ' locales; dejar afuera a los que apuntaban a otro archivo los dejaba colgados apuntando a un
        ' nombre que en la carpeta nueva no existe. Medido en COR - CBBE Body Special: el criterio
        ' viejo (`= Oldosd`, con Oldosd = OsdLocalFullPath.First = "CBBE Body.osd") renombraba 91 de
        ' 120 y la shape Labia perdía sus 28 morphs al clonar.
        RepointLocalDatasTo(IO.Path.GetFileName(New_Osd))
        InvalidateMetadataLookupCache()
        Return True
    End Function

    ''' <summary><paramref name="Prueba"/> if free, else <c>Prueba_0</c>, <c>Prueba_1</c>... - free by the project's one law
    ''' (ShapeNameFree, ola 7g: taken and set-aside shapes and the NIF's blocks), so the name Clone proposes passes
    ''' MotivoNombreInvalido and the one Split takes never lands on a set-aside shape's or a NIF block's name.</summary>
    Public Function Check_Unique_Shapename(Prueba As String) As String
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, cases 10 and 11): HEAD's rule - only the taken shapes (Shapes), name or target.
        If WM_RenderExtensions.GateMutantOn("g7-unique-shapes-only") Then
            Dim i0 = 0
            Dim n0 As String = Prueba
            While Shapes.Any(Function(pf) pf.Nombre.Equals(n0, StringComparison.OrdinalIgnoreCase) OrElse pf.Target.Equals(n0, StringComparison.OrdinalIgnoreCase))
                n0 = Prueba + "_" + i0.ToString
                i0 += 1
            End While
            Return n0
        End If
#End If
        Return If(ShapeNameFree(Prueba), Prueba, PrimerNombreLibre(Prueba, 0, Function(n) ShapeNameFree(n)))
    End Function

    ''' <summary>The first of <paramref name="nombre"/>_n, n from <paramref name="indice"/> up, that <paramref name="libre"/> takes. Leaves in
    ''' <paramref name="indice"/> the one after it: who names several of one base goes on from there instead of trying the taken ones again.</summary>
    Friend Shared Function PrimerNombreLibre(nombre As String, ByRef indice As Integer, libre As Func(Of String, Boolean)) As String
        Do
            Dim candidato = nombre & "_" & indice.ToString(CultureInfo.InvariantCulture)
            indice += 1
            If libre(candidato) Then Return candidato
        Loop
    End Function
    ''' <summary>Nombre de dato libre: ningun &lt;Data&gt; lo usa en su texto Y ningun bloque del .osd local se llama asi (un
    ''' bloque huerfano con ese nombre haria que el dato nuevo resolviera a los dos y los sumara).</summary>
    Public Function Check_Unique_DataName(Prueba As String, slidername As String) As String
        Dim index = 0
        Dim Nuevo As String = Prueba
        While Me.Sliders.SelectMany(Function(pf) pf.Datas).Any(Function(pf) pf.TargetSlider.Equals(Nuevo + slidername, StringComparison.OrdinalIgnoreCase)) OrElse
              (OSDContent_Local IsNot Nothing AndAlso OSDContent_Local.Blocks.Any(Function(b) b.BlockName.Equals(Nuevo + slidername, StringComparison.OrdinalIgnoreCase)))
            Nuevo = Prueba + "_" + index.ToString
            index += 1
        End While
        Return Nuevo + slidername
    End Function


    Public Property Nombre As String
        Get
            Return Nodo.Attributes("name").Value
        End Get
        Set(value As String)
            Nodo.Attributes("name").Value = value
        End Set
    End Property
    Public ReadOnly Property OutputFile As XmlNode
        Get
            Return Nodo.SelectNodes("OutputFile")(0)
        End Get

    End Property
    Public ReadOnly Property OutputPath As XmlNode
        Get
            Return Nodo.SelectNodes("OutputPath")(0)
        End Get
    End Property
    Public ReadOnly Property SourceFile As XmlNode
        Get
            Return Nodo.SelectNodes("SourceFile")(0)
        End Get
    End Property
    Public ReadOnly Property DataFolder As XmlNode
        Get
            Return Nodo.SelectNodes("DataFolder")(0)
        End Get
    End Property
    Public Property OutputFileValue As String
        Get
            Return OutputFile.FirstChild.Value
        End Get
        Set(value As String)
            Nodo.SelectNodes("OutputFile")(0).FirstChild.Value = value
        End Set
    End Property
    Public ReadOnly Property Description As XmlNode
        Get
            If Nodo.SelectNodes("Description").Count = 0 Then Return Nothing
            Return Nodo.SelectNodes("Description")(0)
        End Get

    End Property
    Public Property DescriptionValue As String
        Get
            If IsNothing(Description) Then Return ""
            Return Description.InnerText
        End Get
        Set(value As String)
            If IsNothing(Description) Then
                Dim nue As XmlNode = Me.ParentOSP.xml.CreateElement("Description")
                Nodo.AppendChild(nue)
            End If
            Nodo.SelectNodes("Description")(0).InnerText = value
        End Set
    End Property

    ' Set (creating if absent) a boolean XML attribute to "true"/"false" on the given node.
    Private Shared Sub SetBoolAttr(owner As XmlNode, doc As XmlDocument, name As String, value As Boolean)
        Dim attr As XmlAttribute = owner.Attributes(name)
        If attr Is Nothing Then
            attr = doc.CreateAttribute(name)
            owner.Attributes.Append(attr)
        End If
        attr.Value = If(value, "true", "false")
    End Sub

    ' KeepZappedShapes / PreventMorphFile are BodySlide-format flags that belong on the <OutputFile>
    ' element — that is where the parameterless "New project" constructor (Sub New(OSP As
    ' OSP_Project_Class), above) seeds them and where BodySlide reads/writes
    ' them, exactly like GenWeights. Some older WM builds wrote these two onto the <SliderSet> root
    ' (Nodo) by mistake, so an existing project may carry the user's value there. Read the legacy
    ' root placement FIRST (it must win: the constructor always seeds OutputFile with the "false"
    ' default, which would otherwise mask a legacy "true"); on the next write, drop the stale root
    ' copy and write the canonical OutputFile attribute. This preserves existing WM projects AND makes
    ' the saved .osp correct for BodySlide. Note OutputFile may be Nothing on a malformed set
    ' (SelectNodes("OutputFile")(0) returns Nothing for a missing child) — handled by the guards below.
    Private Shared Function ReadMigratedBoolAttr(canonical As XmlNode, legacy As XmlNode, name As String) As Boolean
        Dim a As XmlAttribute = If(legacy IsNot Nothing, legacy.Attributes(name), Nothing)
        If a Is Nothing AndAlso canonical IsNot Nothing Then a = canonical.Attributes(name)
        If a Is Nothing Then Return False
        Return CBool(a.Value)
    End Function

    Private Shared Sub WriteMigratedBoolAttr(canonical As XmlNode, legacy As XmlNode, doc As XmlDocument, name As String, value As Boolean)
        ' Canonical (OutputFile) is the correct home. If it is missing (malformed set), fall back to the
        ' legacy root node so the value is never silently dropped (the legacy-first reader still returns
        ' it). Normal case: write canonical and drop any stale legacy copy so the file converges.
        If canonical Is Nothing Then
            If legacy IsNot Nothing Then SetBoolAttr(legacy, doc, name, value)
            Return
        End If
        If legacy IsNot Nothing Then
            Dim stale As XmlAttribute = legacy.Attributes(name)
            If stale IsNot Nothing Then legacy.Attributes.Remove(stale)
        End If
        SetBoolAttr(canonical, doc, name, value)
    End Sub

    Public Property KeepZappedShapes As Boolean
        Get
            Return ReadMigratedBoolAttr(OutputFile, Nodo, "KeepZappedShapes")
        End Get
        Set(value As Boolean)
            WriteMigratedBoolAttr(OutputFile, Nodo, Me.ParentOSP.xml, "KeepZappedShapes", value)
        End Set
    End Property
    Public Property PreventMorphFile As Boolean
        Get
            Return ReadMigratedBoolAttr(OutputFile, Nodo, "PreventMorphFile")
        End Get
        Set(value As Boolean)
            WriteMigratedBoolAttr(OutputFile, Nodo, Me.ParentOSP.xml, "PreventMorphFile", value)
        End Set
    End Property

    ''' <summary>
    ''' Cache de <see cref="GenWeights"/>. Hace falta porque el getter resuelve por <c>OutputFile</c>,
    ''' que es un <c>SelectNodes</c> sobre el XmlDocument COMPARTIDO del .osp, y lo leen
    ''' <c>Slider_class.Default_Setting</c>/<c>EffectiveDefault</c> — o sea, desde adentro de los dos
    ''' <c>Parallel.ForEach</c> por shape (render y build). Es la misma razon por la que
    ''' <c>KeepZappedShapes</c> se iza al caller serial en BuildingForm.
    '''
    ''' ⛔ Es un <c>Integer</c> (0 = sin resolver, 1 = False, 2 = True) y NO un <c>Boolean?</c>:
    ''' <c>Nullable(Of Boolean)</c> son DOS campos (<c>hasValue</c> + <c>value</c>) y el modelo de
    ''' memoria de .NET no garantiza que copiarlo sea atomico. Un lector concurrente podia ver
    ''' <c>hasValue=True</c> con el <c>value</c> viejo y devolver False, mandando
    ''' <c>Default_Setting</c> a la rama equivocada — geometria mal, en silencio y no determinista.
    ''' Un Integer alineado si es atomico.
    '''
    ''' ⛔ Memoizar NO alcanza por si solo: con la cache fria, N hilos entrarian juntos al
    ''' <c>SelectNodes</c>. Por eso se SIEMBRA en <see cref="Lee_SlidersAndShapes"/>, que corre serial
    ''' al cargar y al recargar, y ahi mismo queda invalidada la version vieja.
    ''' </summary>
    Private _genWeightsCache As Integer = 0

    Public Property GenWeights As Boolean
        Get
            Dim cached = _genWeightsCache
            If cached <> 0 Then Return cached = 2
            ' Ausente ⇒ TRUE, como `BoolAttribute("GenWeights", true)` de SliderSet.cpp. Devolver False
            ' hacía que un .osp sin el atributo se leyera con la semántica opuesta a BodySlide, tanto
            ' para Multisize() como para qué atributo de default se lee (ver Default_Setting).
            ' WM siempre lo escribe explícito al crear un sliderset, y el corpus medido (4.510 sets)
            ' no tiene ninguno sin él, así que esto sólo gobierna archivos de terceros.
            ' `<OutputFile>` ausente tambien => True: SliderSet.cpp inicializa genWeights=true ANTES
            ' de comprobar si el nodo existe. Sin este guard esto tiraba NRE.
            Dim node = OutputFile
            If IsNothing(node) OrElse IsNothing(node.Attributes("GenWeights")) Then
                _genWeightsCache = 2
                Return True
            End If
            Dim parsed As Boolean
            ' BoolAttribute devuelve el DEFAULT ante un valor no parseable, no una excepcion.
            If Not Boolean.TryParse(node.Attributes("GenWeights").Value, parsed) Then
                _genWeightsCache = 2
                Return True
            End If
            _genWeightsCache = If(parsed, 2, 1)
            Return parsed
        End Get
        Set(value As Boolean)
            ' Un .osp de terceros puede no traer <OutputFile>. El getter lo tolera y devuelve True
            ' (SliderSet.cpp inicializa genWeights=true antes de mirar el nodo), pero el setter
            ' desreferenciaba el owner y tiraba NRE. Salir en silencio tampoco sirve: quien llama es
            ' el checkbox del editor, que se quedaria destildado mientras GenWeights sigue en True y
            ' el build emite _0/_1 contra lo que muestra la UI. Se CREA el nodo, con la misma
            ' convencion que el constructor de sliderset nuevo.
            Dim node = OutputFile
            If IsNothing(node) Then
                Dim nuevo As XmlElement = Me.ParentOSP.xml.CreateElement("OutputFile")
                nuevo.InnerText = "Unknown"
                Nodo.AppendChild(nuevo)
                node = nuevo
            End If
            SetBoolAttr(node, Me.ParentOSP.xml, "GenWeights", value)
            _genWeightsCache = If(value, 2, 1)
        End Set
    End Property
    Public Property OutputPathValue As String
        Get
            Return OutputPath.FirstChild.Value
        End Get
        Set(value As String)
            OutputPath.FirstChild.Value = value
        End Set
    End Property
    Public Property SourceFileValue As String
        Get
            Return SourceFile.FirstChild.Value
        End Get
        Set(value As String)
            Nodo.SelectNodes("SourceFile")(0).FirstChild.Value = value
        End Set
    End Property
    Public ReadOnly Property SourceFileFullPath As String
        Get
            Return IO.Path.Combine(IO.Path.Combine(Directorios.ShapedataRoot, DataFolderValue), IO.Path.GetFileName(SourceFileValue))
        End Get
    End Property
    ''' <summary>Base output path (no extension): Fallout4data\OutputPath\OutputFile</summary>
    Public ReadOnly Property OutputFullPathBase As String
        Get
            Return IO.Path.Combine(Directorios.Fallout4data, OutputPathValue, OutputFileValue)
        End Get
    End Property

    ''' <summary>
    ''' La ruta que se estampa en el <c>BODYTRI</c> del NIF de salida: relativa a <c>Meshes\</c>, que es
    ''' como la resuelven f4ee (FO4) y skee (SSE).
    '''
    ''' Se calcula igual que el canónico (BodySlideApp.cpp), sobre el path RELATIVO del
    ''' proyecto y con dos pasadas: colapsar corridas de separadores, y borrar todo hasta el ÚLTIMO
    ''' <c>meshes\</c> (el <c>.*</c> es greedy) sin distinguir mayúsculas.
    '''
    ''' ⛔ No sirve <c>Path.GetRelativePath(...\Meshes, ruta)</c>, que es lo que había, y no por
    ''' prolijidad: cuando el <c>OutputPath</c> NO cuelga de <c>Meshes\</c> ese método devuelve un
    ''' <c>..\</c> para subir, y un BODYTRI con <c>..\</c> no lo resuelve ningún consumidor ⇒ el mesh
    ''' sale sin morphs in-game, en silencio. El canónico ante ese mismo caso no encuentra el ancla y
    ''' deja la ruta como está. Segundo caso, más raro pero igual de real: un <c>OutputPath</c> con
    ''' <c>Meshes\</c> repetido (<c>Meshes\armor\Meshes\x</c>) — greedy corta por el último y
    ''' GetRelativePath por el primero, o sea dos rutas distintas para el mismo proyecto.
    '''
    ''' ⛔⛔ DIVERGENCIA DELIBERADA, y es la única de este método: el ancla es un SEGMENTO de ruta
    ''' (<c>(?:^|\)meshes\</c>), no la subcadena <c>meshes\</c> que usa el canónico. Su regex no tiene
    ''' límite de segmento, así que CUALQUIER carpeta cuyo nombre TERMINE en "meshes" se come la ruta.
    ''' No es hipotético: medido sobre los 4.710 sliderSets del disco, hay exactamente uno,
    ''' <c>Boots - Long.osp</c> con <c>OutputPath = meshes\ManoloCloned\ChicGeek-Meshes</c>, donde la
    ''' regex literal devuelve <c>NX2C-SlootSuit.tri</c> — un BODYTRI que apunta a un archivo que no
    ''' está ahí. Anclando por segmento el resultado es IDÉNTICO al del canónico en 4.709 de 4.710, y
    ''' en el que sobra el canónico está roto. Predicho y medido: cero cambios de bytes sobre el disco.
    ''' </summary>
    Public ReadOnly Property BodyTriRelativePath As String
        Get
            Dim p As String = IO.Path.Combine(If(OutputPathValue, ""), If(OutputFileValue, "")) & ".tri"
            p = System.Text.RegularExpressions.Regex.Replace(p, "[/\\]+", "\")
            Return System.Text.RegularExpressions.Regex.Replace(
                p, "^.*(?:^|\\)meshes\\", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
        End Get
    End Property

    ''' <summary>
    ''' Rewrites OutputPathValue to meshes\ManoloCloned\&lt;packName&gt;\... (same idea as the
    ''' "Change out dir" option in Agrega_Proyecto, but with the pack name as an extra subfolder so
    ''' builds of different packs can't overwrite each other). Guarantees the pack subfolder:
    ''' if the path is already under ManoloCloned\ but not yet under the pack, the pack is inserted
    ''' right after ManoloCloned\; if the pack is already there, the path is left untouched (no
    ''' duplication). Meant to run on the temporary build clone, not on the persisted project.
    ''' </summary>
    Public Sub ForceClonedOutputDir(packName As String)
        Const clonedSeg As String = "ManoloCloned\"
        Dim safePack = String.Join("_"c, If(packName, "").Split(IO.Path.GetInvalidFileNameChars())).Trim()
        Dim current = OutputPathValue.Correct_Path_Separator

        If current.Contains("ManoloCloned", StringComparison.OrdinalIgnoreCase) Then
            ' Already cloned. With no pack to add, or a bare "ManoloCloned" leaf without a following
            ' segment boundary, leave the path as-is.
            If String.IsNullOrEmpty(safePack) Then Return
            Dim idx = current.IndexOf(clonedSeg, StringComparison.OrdinalIgnoreCase)
            If idx < 0 Then Return
            Dim tailStart = idx + clonedSeg.Length
            Dim tail = current.Substring(tailStart)
            ' If the segment right after ManoloCloned\ is already the pack, don't duplicate it.
            If String.Equals(tail.Split("\"c)(0), safePack, StringComparison.OrdinalIgnoreCase) Then Return
            OutputPathValue = current.Substring(0, tailStart) & safePack & "\" & tail
            Return
        End If

        ' Not cloned yet: prepend meshes\ManoloCloned\<pack>\, preserving an existing leading meshes\.
        Dim prefix = If(String.IsNullOrEmpty(safePack), "meshes\" & clonedSeg, "meshes\" & clonedSeg & safePack & "\")
        If current.StartsWith("meshes\", StringComparison.OrdinalIgnoreCase) Then
            OutputPathValue = String.Concat(prefix, current.AsSpan("meshes\".Length))
        Else
            OutputPathValue = prefix & current
        End If
    End Sub

    Public Property DataFolderValue As String
        Get
            Return DataFolder.FirstChild.Value
        End Get
        Set(value As String)
            Nodo.SelectNodes("DataFolder")(0).FirstChild.Value = value
        End Set

    End Property

    ''' <summary>
    ''' Path completo del <c>.osd</c> CANÓNICO del proyecto: el que escribe
    ''' <see cref="Save_Shapedatas"/> y al que apuntan TODOS los <c>&lt;Data local&gt;</c> después de
    ''' guardar.
    '''
    ''' ⛔ ÚNICA expresión válida. Antes convivían dos: <c>SourceFileFullPath.Replace(".nif",".osd")</c>
    ''' sobre el path COMPLETO (que reemplaza TODAS las ocurrencias, así que una carpeta o un nombre
    ''' que contenga ".nif" corrompe el destino) en Save_Shapedatas, y
    ''' <c>GetFileName(...).Replace(...)</c> en los otros seis sitios. Si las dos divergen, el .osp
    ''' termina apuntando a un archivo que no existe. Es el MISMO bug que el comentario de
    ''' Save_Shapedatas ya documenta haber arreglado para el sidecar .hht y que aquí había quedado.
    '''
    ''' Medido sobre el corpus (3.740 sliderSets de FO4+SSE): 0 SourceFile sin extensión .nif y 0
    ''' paths con ".nif" más de una vez ⇒ ChangeExtension es byte-equivalente al Replace anterior.
    ''' </summary>
    Public ReadOnly Property LocalOsdFullPath As String
        Get
            Return IO.Path.ChangeExtension(SourceFileFullPath, ".osd")
        End Get
    End Property

    ''' <summary>Nombre sin carpeta de <see cref="LocalOsdFullPath"/>: es lo que va en el
    ''' <c>TargetOsd</c> de un <c>&lt;Data&gt;</c> local.</summary>
    Public ReadOnly Property LocalOsdFileName As String
        Get
            Return IO.Path.GetFileName(LocalOsdFullPath)
        End Get
    End Property

    ''' <summary>
    ''' Apunta TODOS los <c>&lt;Data&gt;</c> locales al <c>.osd</c> <paramref name="destinoOsd"/> (nombre
    ''' sin carpeta). Es la mitad "y el .osp dice lo mismo" del colapso N→1 de
    ''' <see cref="Save_Shapedatas"/>, y la usa también Update_Names al renombrar un proyecto.
    '''
    ''' ⛔ SALTEA todo <c>&lt;Data&gt;</c> cuyo texto no sea EXACTAMENTE <c>archivo\bloque</c>. El setter
    ''' de <see cref="Slider_Data_class.TargetOsd"/> reconstruye el texto como
    ''' <c>valor &amp; "\" &amp; TargetSlider</c>, y <c>TargetSlider</c> es el SEGUNDO segmento
    ''' (<c>parts(1)</c>), no el último. El canónico en cambio normaliza '/'→'\' primero
    ''' (StringStuff.cpp) y recién ahí parte por el ÚLTIMO separador (SliderSet.cpp).
    ''' O sea que con un texto de TRES segmentos (<c>sub\file.osd\bloque</c>) o de UNO
    ''' (<c>file.osd/bloque</c>, sin backslash) el setter BORRARÍA el nombre del bloque — en silencio, y
    ''' sin vuelta atrás una vez grabado el .osp.
    '''
    ''' Medido sobre el corpus instalado: de 447.827 <c>&lt;Data local&gt;</c>, CERO tienen una cantidad
    ''' de backslash distinta de 1 ⇒ hoy este guard no saltea ni uno. Los 10 que traen '/' lo tienen
    ''' DENTRO del nombre del bloque ("Remove Bow Ties - Bra L/R") y sobreviven intactos, porque
    ''' <c>parts(1)</c> se lleva todo el resto. El guard existe para los .osp de TERCEROS, que es lo que
    ''' la app se encuentra distribuida y que ninguna medición mía cubre.
    ''' </summary>
    Private Sub RepointLocalDatasTo(destinoOsd As String)
        If String.IsNullOrEmpty(destinoOsd) Then Exit Sub

        ' ⛔ Archivos que REALMENTE aportaron bloques a esta carga. OSD_Class.Load saltea en silencio
        ' todo .osd que no exista en disco (mod instalado a medias, BA2 sin extraer, borrado a mano),
        ' así que un <Data> puede nombrar un archivo cuyos bloques NUNCA llegaron a memoria. Re-apuntar
        ' ESE <Data> borraría el único registro de dónde vivían sus morphs: Save_As no los va a escribir
        ' en el destino (no los tiene), y restaurar el archivo después ya no arreglaría nada porque el
        ' .osp perdió el nombre. Es pérdida IRREVERSIBLE, así que esos se dejan intactos.
        ' Un <Data> cuyo archivo sí cargó se re-apunta aunque su bloque no esté adentro (colgado):
        ' ahí no hay nada que perder y es lo que mantiene el invariante de "un solo .osd" para los 33
        ' proyectos del corpus que leen de un archivo y escriben en otro.
        Dim archivosCargados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If OSDContent_Local IsNot Nothing AndAlso OSDContent_Local.Blocks IsNot Nothing Then
            For Each b In OSDContent_Local.Blocks
                If b IsNot Nothing AndAlso Not String.IsNullOrEmpty(b.SourceOsdFile) Then archivosCargados.Add(b.SourceOsdFile)
            Next
        End If

        For Each slid In Sliders
            For Each dat In slid.Datas
                If Not dat.Islocal Then Continue For
                ' <Data/> sin texto: FullText tiraría NullReference. El canónico lo descarta igual
                ' (fileName vacío no llega a los 4 caracteres que exige SliderSet.cpp).
                If dat.Nodo Is Nothing OrElse dat.Nodo.FirstChild Is Nothing Then Continue For
                If dat.FullText.Split("\"c).Length <> 2 Then Continue For
                If dat.TargetOsd.Equals(destinoOsd, StringComparison.OrdinalIgnoreCase) Then Continue For
                If Not archivosCargados.Contains(dat.TargetOsd) Then Continue For
                dat.TargetOsd = destinoOsd
            Next
        Next
    End Sub

    Public ReadOnly Property OsdLocalFullPath As IEnumerable(Of String)
        Get
            Dim result = Sliders.SelectMany(Function(pf) pf.Datas.Where(Function(pq) pq.Islocal = True).Select(Function(pq) IO.Path.Combine(IO.Path.Combine(Directorios.ShapedataRoot, DataFolderValue), IO.Path.GetFileName(pq.TargetOsd.ToString)))).Distinct
            ' ⛔ Los dos fallbacks usan LocalOsdFullPath, NO una expresión propia. Este es el camino de
            ' LECTURA (decide qué .osd se cargan y alimenta GetShapeDataSignature) y tiene que dar
            ' EXACTAMENTE el mismo string que el de ESCRITURA. Tenían `SourceFileValue.Replace(".nif",
            ' ".osd")`, que diverge por DOS ejes: Replace pisa todas las ocurrencias (ChangeExtension
            ' sólo la extensión) y usa SourceFileValue CRUDO (SourceFileFullPath lo pasa por
            ' GetFileName). Con un SourceFile sin extensión .nif se leía de un archivo y se escribía en
            ' otro — el mismo bug que Save_Shapedatas dice haber cerrado.
            If Not result.Any() Then
                Return {LocalOsdFullPath}
            End If
            If result.Count = 1 AndAlso result(0) = IO.Path.Combine(Directorios.ShapedataRoot, DataFolderValue) Then
                Return {LocalOsdFullPath}
            End If
            Return result
        End Get
    End Property
    ''' <summary>Rutas de los .osd EXTERNOS que este sliderSet necesita.
    ''' <para>⛔ EL <c>DataFolder</c> ES UNA LISTA DE LUGARES DONDE BUSCAR, no una carpeta. El canónico
    ''' las prueba EN ORDEN y se queda con la PRIMERA donde el archivo existe, dejando la primera de
    ''' todas como candidata de reserva (<c>SliderSet.cpp:60-71</c>, <c>ResolveSliderDataFile</c>). Acá
    ''' se usaba <c>.Last</c> a secas, sin mirar si estaba, y <c>OSD_Class.Load</c> saltea el que falta
    ''' con un <c>Continue For</c> mudo: ni el preview ni el build decían nada.</para>
    ''' <para>MEDIDO: en el corpus hay UN caso multi-carpeta real, <c>Tera Collection.osp</c> /
    ''' <c>Tera Deathshell SSE</c>, con <c>DataFolder="CBBE;References"</c> y <b>137</b> <c>&lt;Data&gt;</c>
    ''' externos a <c>CBBE Body.osd</c>. El archivo está en <c>ShapeData\CBBE\</c> y NO está en
    ''' <c>ShapeData\References\</c>, así que se perdían los 137. La misma clase ya usaba el orden
    ''' correcto en <c>IsExternal</c> y en <c>IsSafeReference</c>: sólo esto quedó al revés.</para>
    ''' <para>⛔ EL MEMO NO ES OPCIONAL. Esto agrega un <c>File.Exists</c> por <c>&lt;Data&gt;</c>, que en
    ''' este repo cuesta 12-30 µs y ya fue la causa nº1 de una regresión de parseo medida. Y el
    ''' <c>.Distinct</c> filtra DESPUÉS del <c>Select</c>, así que en ese proyecto serían 137 sondas para
    ''' terminar en 1 ruta — y esta propiedad la consume también <c>GetShapeDataSignature</c>, el chequeo
    ''' de validez de caché, que corre muchísimo más seguido. Con memo: 1 sonda.</para>
    ''' <para>⛔ MEMO LOCAL A LA EVALUACIÓN, NUNCA DE INSTANCIA: cachearía el estado del filesystem, que
    ''' cambia mientras el proceso vive. Mismo motivo por el que <c>PluginManager.IsLightSlot</c> lleva su
    ''' "NO MEMOIZAR".</para></summary>
    Public ReadOnly Property OsdExternalFullPath As IEnumerable(Of String)
        Get
            Dim memo As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            ' ⛔ `.ToList()` NO ES COSMÉTICO: sin él la cadena queda DIFERIDA y el `memo` —que cachea
            ' resultados de `File.Exists`— sobrevive dentro del enumerable devuelto, así que se re-usaría
            ' en cada enumeración posterior y en cualquier momento futuro en que el llamador lo recorra.
            ' Eso es exactamente el "cachear estado del filesystem" que el remarks de arriba prohíbe.
            ' Materializando acá, el memo muere con la llamada, que es lo que el remarks promete.
            Return Sliders.SelectMany(Function(pf) pf.Datas.Where(Function(pq) pq.Islocal = False).
                                                           Select(Function(pq) ResolverOsdExterno(pq, memo))).Distinct.ToList()
        End Get
    End Property

    ''' <summary>Resuelve un <c>&lt;Data&gt;</c> externo a ruta con la ley del canónico: la primera carpeta
    ''' del <c>DataFolder</c> donde el archivo EXISTE; si no está en ninguna, la primera de la lista.
    ''' Ver el remarks de <see cref="OsdExternalFullPath"/> para el porqué del memo.</summary>
    Private Shared Function ResolverOsdExterno(dat As Slider_Data_class, memo As Dictionary(Of String, String)) As String
        Dim carpetas = dat.RelatedShape.Datafolder
        Dim archivo = IO.Path.GetFileName(dat.TargetOsd.ToString)
        Dim clave = String.Join(";", carpetas) & "|" & archivo
        Dim hit As String = Nothing
        If memo.TryGetValue(clave, hit) Then Return hit

        Dim candidata As String = Nothing
        For Each carpeta In carpetas
            Dim ruta = IO.Path.Combine(IO.Path.Combine(Directorios.ShapedataRoot, carpeta), archivo)
            If candidata Is Nothing Then candidata = ruta          ' reserva = la PRIMERA de la lista
            If IO.File.Exists(ruta) Then
                candidata = ruta
                Exit For
            End If
        Next
        memo(clave) = candidata
        Return candidata
    End Function

    Public Sub Remove_DataShapeFiles()
        Dim Legacy_Nif = SourceFileFullPath
        ' Misma expresión que el resto: era una cuarta copia de la misma verdad.
        Dim Legacy_Osd = LocalOsdFullPath
        Dim Legacy_htt = IO.Path.ChangeExtension(Legacy_Nif, ".hht")

        Dim Built_Nif = Me.OutputFullPathBase & ".nif"
        ' Los artefactos del BUILD se derivan de OutputFullPathBase, NO del path de ShapeData. Antes
        ' salían de Legacy_Nif, así que se intentaba borrar un .txt/.tri inexistente bajo ShapeData y
        ' el .txt de HHS realmente construido quedaba huérfano en Data — y lo terminaba heredando el
        ' siguiente proyecto que buildeara al mismo nombre de salida.
        Dim Built_htt = Me.OutputFullPathBase & ".txt"
        Dim Built_Tri = Me.OutputFullPathBase & ".tri"

        If IO.File.Exists(Legacy_Nif) Then IO.File.Delete(Legacy_Nif)
        If IO.File.Exists(Legacy_Osd) Then IO.File.Delete(Legacy_Osd)
        If IO.File.Exists(Legacy_htt) Then IO.File.Delete(Legacy_htt)
        ' El sidecar del path histórico también: si no, sobrevive al borrado y lo re-importa el
        ' próximo proyecto que se llame igual dentro del mismo pack.
        Dim Legacy_htt_old As String = HighHeelSidecarLegacyPath
        If Legacy_htt_old.Length > 0 AndAlso IO.File.Exists(Legacy_htt_old) Then IO.File.Delete(Legacy_htt_old)

        If WM_Config.Current.Settings_Build.DeleteWithProject Then
            ' El .txt de tacones es FO4: en SSE el HH viaja dentro del NIF, que se borra abajo.
            If Config_App.Current.Game = Config_App.Game_Enum.Fallout4 AndAlso IO.File.Exists(Built_htt) Then IO.File.Delete(Built_htt)
            If IO.File.Exists(Built_Tri) Then IO.File.Delete(Built_Tri)
            FilesDictionary_class.RemoveLooseEntry(IO.Path.GetRelativePath(Directorios.Fallout4data, Built_htt).Correct_Path_Separator)
            FilesDictionary_class.RemoveLooseEntry(IO.Path.GetRelativePath(Directorios.Fallout4data, Built_Tri).Correct_Path_Separator)
            ' ⛔ La derivación de los NIF de salida sale de UN solo lugar (ver BuildingForm.NifsEscritos):
            ' era la CUARTA copia de la misma expresión, junto con el escritor y los dos barridos.
            For Each fil In BuildingForm.NifsEscritos(Me.OutputFullPathBase, Multisize())
                BuildingForm.BorrarArtefactoYDesregistrar(fil)
            Next
            If Config_App.Current.Game = Config_App.Game_Enum.Skyrim Then
                Dim Built_Xml = Me.OutputFullPathBase & ".xml"
                If IO.File.Exists(Built_Xml) Then IO.File.Delete(Built_Xml)
                FilesDictionary_class.RemoveLooseEntry(IO.Path.GetRelativePath(Directorios.Fallout4data, Built_Xml).Correct_Path_Separator)
            End If
        End If


        Dim Dir = IO.Path.GetDirectoryName(Legacy_Nif)
        If IO.Directory.Exists(Dir) Then
            If IO.Directory.GetFileSystemEntries(Dir).Length = 0 Then
                IO.Directory.Delete(Dir)
            End If
        End If
        Dir = IO.Path.GetDirectoryName(Built_Nif)
        If IO.Directory.Exists(Dir) Then
            If IO.Directory.GetFileSystemEntries(Dir).Length = 0 Then
                IO.Directory.Delete(Dir)
            End If
        End If
    End Sub


    Public Sub RemoveShape(Shape As Shape_class)
        If Not IsNothing(Shape.RelatedNifShape) Then QuitarDelNif(Shape.RelatedNifShape)
        QuitarDelProyecto(Shape)
    End Sub

    ''' <summary>La mitad del NIF de <see cref="RemoveShape"/>: el bloque de la shape, con su clausura y su animacion, y su material
    ''' (Nifcontent_Class_Manolo.RemoveShape_Manolo). Recibe el bloque.</summary>
    Friend Sub QuitarDelNif(enNif As NiflySharp.INiShape)
        NIFContent.RemoveShape_Manolo(enNif)
    End Sub

    ''' <summary>La mitad del proyecto de <see cref="RemoveShape"/>: los datos de slider de la shape, sus bloques OSD locales, sus nodos del .osp
    ''' y ella. No toca el NIF.</summary>
    Friend Sub QuitarDelProyecto(Shape As Shape_class)
        QuitarDatos(Sliders.SelectMany(Function(slid) slid.DatasDelOsp()).Where(Function(dat) dat.RelatedShape Is Shape).ToList())
        Nodo.RemoveChild(Shape.Nodo)
        Shapes.Remove(Shape)
        Shape.BloqueDelNif = Nothing
        InvalidateAllLookupCaches()
    End Sub

    ''' <summary>El slider del proyecto, zap o comun, que ya usa ese nombre; Nothing si esta libre. Sin distinguir mayusculas: con el nombre exacto la lectura los une
    ''' (<see cref="FusionaSlidersHomonimos"/>) y el nuevo se pierde; si solo cambian las mayusculas, los datos de una misma pieza chocan y el proyecto no vuelve a
    ''' abrir ("Duplicated Slider Data", Load_and_Check_Shapedata).</summary>
    Public Function SliderConNombre(nombre As String) As Slider_class
        Return Sliders.FirstOrDefault(Function(s) s.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase))
    End Function

    ''' <summary>Saca un slider del proyecto: sus datos, sus bloques OSD locales y todos los nodos &lt;Slider&gt; del .osp que la app lee como el
    ''' (<see cref="Slider_class.Repetidos"/>): si quedaba uno, el slider borrado volvia al reabrir.</summary>
    Friend Sub QuitarSlider(slid As Slider_class)
        QuitarDatos(slid.DatasDelOsp().ToList())
        For Each s In slid.Repetidos
            Nodo.RemoveChild(s.Nodo)
        Next
        Nodo.RemoveChild(slid.Nodo)
        Sliders.Remove(slid)
        NotifySlidersChanged()
        InvalidateAllLookupCaches()
    End Sub

    ''' <summary>Saca esos &lt;Data&gt; del .osp y de su slider, y del .osd local sus bloques, salvo los que nombra algun dato que queda. La unica baja de
    ''' datos: la usan <see cref="QuitarDelProyecto"/> y <see cref="QuitarSlider"/>, que invalidan los indices al terminar.</summary>
    Private Sub QuitarDatos(datos As List(Of Slider_Data_class))
        For Each dat In datos
            dat.Nodo.ParentNode.RemoveChild(dat.Nodo)   ' no siempre es el nodo de su slider: el de un <Slider> repetido sigue en el suyo
            dat.ParentSlider.Datas.Remove(dat)
        Next
        Dim quedan As New HashSet(Of String)(Sliders.SelectMany(Function(s) s.DatasDelOsp()).Where(Function(d) d.Islocal).Select(Function(d) d.Nombre), StringComparer.OrdinalIgnoreCase)
        For Each block In datos.Where(Function(d) d.Islocal AndAlso Not quedan.Contains(d.Nombre)).SelectMany(Function(d) d.RelatedLocalOSDBlocks).ToList()
            OSDContent_Local.Blocks.Remove(block)
        Next
    End Sub

    ''' <summary>Path Data-relative con prefijo "Data\" para el NiStringExtraData SMP, desde un path de disco
    ''' del XML (convención KS Hairdos = "Data\meshes\...\x.xml"). Usado al grabar/buildear para ajustar el
    ''' link in-NIF a dónde queda el sidecar.</summary>
    Public Shared Function BuildSmpInNifPath(xmlDiskPath As String) As String
        If String.IsNullOrWhiteSpace(xmlDiskPath) Then Return Nothing
        Dim rel = IO.Path.GetRelativePath(Directorios.Fallout4data, xmlDiskPath).Correct_Path_Separator
        Return "Data\" & rel
    End Function

    ''' <summary>Escribe los cuatro archivos hermanos del proyecto (.osd, .nif, .hht y el .xml de SMP).
    ''' <para>⛔⛔ UNA SOLA PREGUNTA, RESUELTA ANTES DE ESCRIBIR NADA. La misma ley —"no pisar si existe y
    ''' no se pidió overwrite"— estaba escrita CUATRO veces y cada una la interpretaba distinto: el .osd
    ''' preguntaba y devolvía Boolean, el .nif preguntaba y hacía <c>Exit Sub</c> sin avisarle a nadie, el
    ''' .hht TIRABA una excepción sin preguntar, y el .xml de SMP se salteaba en silencio. El resultado:
    ''' con el destino ya existente se escribía el .osd, se re-apuntaba el .osp, se escribía el .nif y
    ''' recién ahí <c>SaveHighHeel</c> reventaba — proyecto a medio escribir y excepción no manejada. Y si
    ''' el usuario contestaba "No" al NIF, el .osp ya había quedado apuntando a un .osd nuevo con un .nif
    ''' viejo.</para>
    ''' <para>Ahora se juntan los destinos que EXISTEN, se pregunta una vez nombrándolos, y o se escribe
    ''' TODO o no se toca NADA (ni se re-apunta el .osp). Después de decidir se baja
    ''' <c>OverwriteShapeFiles = True</c>, así que ninguno de los cuatro vuelve a preguntar por su cuenta
    ''' — de paso, ESTE camino deja de abrir un modal desde <c>NifContent_Class</c>, que es librería
    ''' distribuida y no tiene por qué hablarle al usuario.</para>
    ''' <para>⚠️ SIN SOBREVENDERLO: los <c>MsgBox</c> por-archivo SIGUEN existiendo en
    ''' <c>NifContent_Class.Save_As_Manolo</c> y en <c>OSD_Class.Save_As</c>, y otros llamadores
    ''' (p.ej. <c>CreatefromNif_Form</c>) los siguen disparando. Lo unificado es ESTE camino, no la
    ''' política del proyecto entero: siguen conviviendo dos, y ninguna sabe de la otra.</para></summary>
    ''' <summary><paramref name="lote"/> OPCIONAL: los CUATRO archivos que escribe este metodo, mas el
    ''' `.osp` que escribe <c>Save_Pack</c> DESPUES, son UNA unidad para el usuario. Con lote, un fallo en
    ''' cualquier etapa devuelve TODAS las anteriores; sin lote (el default) cada etapa es transaccional
    ''' por su cuenta y un fallo en la etapa N deja 1..N-1 escritas y SIN copia — el proyecto queda
    ''' mezclando archivos nuevos y viejos. Ver <c>EscrituraEnElLugar.NuevoLote</c>.</summary>
    Public Function Save_Shapedatas(OverwriteShapeFiles As Boolean,
                                    Optional lote As BSA_BA2_Library_DLL.EscrituraEnElLugar.LoteConCopias = Nothing) As Boolean
        Dim New_Nif = SourceFileFullPath
        Dim New_Osd = LocalOsdFullPath

        ' El path del sidecar de SMP se necesita ACÁ para la pregunta; más abajo se vuelve a usar tal cual.
        Dim smpXmlPath As String = Nothing
        If Config_App.Current.Game = Config_App.Game_Enum.Skyrim Then
            smpXmlPath = IO.Path.ChangeExtension(New_Nif, ".xml")
        End If

        If Not OverwriteShapeFiles Then
            Dim yaExisten As New List(Of String)()
            If IO.File.Exists(New_Osd) Then yaExisten.Add(IO.Path.GetFileName(New_Osd))
            If IO.File.Exists(New_Nif) Then yaExisten.Add(IO.Path.GetFileName(New_Nif))
            ' El .hht entra aunque no haya tacones: sin `HighHeelAuthored` el guardado lo BORRA, que para
            ' el usuario es igual de destructivo que pisarlo.
            If Not String.IsNullOrEmpty(HighHeelSidecarPath) AndAlso IO.File.Exists(HighHeelSidecarPath) Then
                yaExisten.Add(IO.Path.GetFileName(HighHeelSidecarPath))
            End If
            If smpXmlPath IsNot Nothing AndAlso IO.File.Exists(smpXmlPath) Then
                yaExisten.Add(IO.Path.GetFileName(smpXmlPath))
            End If
            ' ⛔ EL .hht LEGACY TAMBIÉN SE ANUNCIA. `SaveHighHeel` lo BORRA al final cuando el sidecar
            ' canónico tiene otro nombre, y quedaba fuera del inventario — el diálogo promete listar todo
            ' lo que se reemplaza y estaba borrando un archivo sin nombrarlo.
            Dim hhLegacy = HighHeelSidecarLegacyPath
            If Not String.IsNullOrEmpty(hhLegacy) AndAlso
               Not hhLegacy.Equals(HighHeelSidecarPath, StringComparison.OrdinalIgnoreCase) AndAlso
               IO.File.Exists(hhLegacy) Then
                yaExisten.Add(IO.Path.GetFileName(hhLegacy))
            End If

            If yaExisten.Count > 0 Then
                Dim lista = String.Join(Environment.NewLine & "  • ", yaExisten)
                If MsgBox("These project files already exist and will be replaced:" & Environment.NewLine &
                          Environment.NewLine & "  • " & lista & Environment.NewLine & Environment.NewLine &
                          "Replace them?", vbYesNo Or vbExclamation, "Save project") = MsgBoxResult.No Then
                    ' ⛔ NO se escribe NADA y el .osp queda como estaba.
                    ' ⚠️ ESTE Return False SE SALTEA EL EPÍLOGO del final (`ShapeDataLoaded = False`,
                    ' `LastShapeDataSignature = ""`, `Unreadable_NIF = False`), que antes corría siempre.
                    ' Es DELIBERADO y es lo correcto: esas tres líneas fuerzan una recarga desde disco, y
                    ' acá justamente no se escribió nada, así que lo que hay en memoria sigue siendo la
                    ' verdad y los `<Data local>` siguen apuntando a los archivos viejos (RepointLocalDatasTo
                    ' tampoco corrió). Marcar "recargá" mandaría a leer un .osd que puede no existir.
                    ' ⚠️ EL LLAMADOR TIENE QUE MIRAR ESTE False. `Agrega_Proyecto` deshace su `AddProject`
                    ' y devuelve Nothing SIN grabar el .osp. (Antes decía que el .osp se grababa igual: eso
                    ' describía el comportamiento viejo y era justo lo que dejaba el proyecto fantasma.)
                    Return False
                End If
            End If
            ' Decidido. A partir de acá nadie más pregunta.
            OverwriteShapeFiles = True
        End If

        ' ⭐ Al guardar queda SIEMPRE UN SOLO .osd local, y el .osp dice eso.
        '
        ' Save_As ya escribía TODOS los bloques locales en este único archivo, pero nadie reescribía
        ' los <Data>: el .osp seguía repartiéndolos entre los N archivos de origen. Dos consecuencias
        ' medidas, las dos silenciosas:
        '   · con N archivos, los bloques quedaban DUPLICADOS (en el original y en el destino) y la
        '     búsqueda por nombre los devolvía dos veces ⇒ morphs al doble de amplitud;
        '   · con UN archivo cuyo nombre no fuera <sourcefile>.osd, se escribía en un archivo y se
        '     leía de otro ⇒ CADA EDICIÓN SE PERDÍA en la recarga (forzada por el reset de
        '     LastShapeDataSignature de más abajo). Medido: 33 sliderSets del corpus están así
        '     (32 en SSE, 1 en FO4) — p.ej. "CBBE Vanilla - Body - Chef" lee Barkeeper.osd y escribe
        '     Chef.osd.
        '
        ' Es lo mismo que hace OutfitStudio al guardar: un solo .osd y el .osp reescrito para
        ' apuntarle (OutfitProject.cpp).
        '
        ' ⛔ Sólo si Save_As escribió DE VERDAD. Si el usuario dijo "No" al reemplazar, re-apuntar los
        ' <Data> dejaría el .osp señalando un archivo que no existe.
        ' ⚠️ ESTE GATE NO PUEDE DISPARARSE Y LO DIGO EN VEZ DE FINGIR QUE PROTEGE. Arriba se fuerza
        ' `OverwriteShapeFiles = True` incondicionalmente, asi que la rama "el usuario dijo No" de
        ' `Save_As` es inalcanzable desde aca, y `Header` nunca es Nothing (se inicializa en la
        ' declaracion y su unica asignacion viene de ReadBytes). Desde este llamador `Save_As` devuelve
        ' True o TIRA. Se conserva por contrato —si mañana alguien saca el forzado, esto ya esta— pero
        ' NO es la red del borrado del original: esa la abre el `Throw` posterior a `FileMode.Create`,
        ' que trunca el destino y sube sin Try por Agrega_Proyecto ni Rename_Clone_Target. Sigue abierto.
        Dim osdEscrito As Boolean = OSDContent_Local.Save_As(New_Osd, OverwriteShapeFiles, lote)
        If Not osdEscrito Then Return False
        If osdEscrito Then
            ' ⛔ SIN invalidar caches, a propósito. Los lookup caches se indexan por NOMBRE de bloque
            ' (_LocalOsdBlocksByNameCache) y se construyen desde OSDContent_Local.Blocks, que no se
            ' tocó; y OsdLocalFullPath / GetShapeDataSignature se calculan en vivo desde el XML, sin
            ' caché. O sea que no queda nada rancio. Invalidar acá era peor: más abajo se pone
            ' ShapeDataLoaded=False, y con eso EnsureShapeDataLookupCacheCore corta en su guard
            ' temprano y deja los diccionarios VACÍOS — cualquier lectura de bloques posterior al
            ' guardado vería cero bloques en vez de los de siempre.
            RepointLocalDatasTo(IO.Path.GetFileName(New_Osd))
        End If

        ' SSE: mantener el link in-NIF de física HDT-SMP ("HDT Skinned Mesh Physics Object") sincronizado
        ' con el sidecar del proyecto — mismo modelo que HH_OFFSET/.hht para tacones. Se ajusta el path
        ' ANTES de guardar el NIF; el motor lee ESE path, no el basename del sidecar.
        If Config_App.Current.Game = Config_App.Game_Enum.Skyrim Then
            If Not String.IsNullOrEmpty(PhysicsXmlContent) Then
                NIFContent.SetSmpPhysicsXmlPath(BuildSmpInNifPath(smpXmlPath))
            Else
                NIFContent.RemoveSmpPhysicsExtraData()
            End If
        End If

        ' Con copia: esto es el guardado del PROYECTO desde el editor, o sea dato del usuario. El NIF de
        ' salida del build usa Save_As_Manolo a secas (son cientos por corrida y se regeneran).
        NIFContent.Save_As_Manolo_ConCopia(New_Nif, OverwriteShapeFiles, lote)
        ' Path canónico via ChangeExtension: el Replace(".nif", ...) reemplazaba TODAS las
        ' ocurrencias, así que una carpeta o un nombre que contuviera ".nif" corrompía el destino.
        SaveHighHeel(HighHeelSidecarPath, OverwriteShapeFiles, lote)

        ' SSE: save or delete HDT-SMP XML physics sidecar alongside NIF (path ya ajustado in-NIF arriba)
        If Config_App.Current.Game = Config_App.Game_Enum.Skyrim Then
            If Not String.IsNullOrEmpty(PhysicsXmlContent) Then
                If OverwriteShapeFiles OrElse Not IO.File.Exists(smpXmlPath) Then
                    ' ⛔ CON COPIA: éste es el sidecar de física del PROYECTO —dato del usuario, guardado
                    ' desde el editor— no la salida de build (ésa la escribe BuildingForm por `Escribir`).
                    ' Y no puede ir por WriteAllText: CREATE_ALWAYS sobre un destino OCULTO da
                    ' ACCESS_DENIED. Ver Ba2_Bsa_Library\EscrituraEnElLugar.vb.
                    ' conBom:=True = lo que emitía `WriteAllText(..., Encoding.UTF8)`, que SÍ escribe BOM
                    ' (Encoding.UTF8 tiene encoderShouldEmitUTF8Identifier = True). Los bytes de un
                    ' artefacto que lee un tercero (HDT-SMP) no se cambian de paso en un fix de otra cosa.
                    EscribirTextoUtf8(smpXmlPath, PhysicsXmlContent, conCopia:=True, conBom:=True, lote:=lote)
                End If
            ElseIf IO.File.Exists(smpXmlPath) Then
                ' ⛔ BORRADO COMO ETAPA DEL LOTE. Era un `IO.File.Delete` crudo en medio de la cadena:
                ' si una etapa POSTERIOR fallaba, el lote devolvia los archivos que habia reemplazado y
                ' este sidecar quedaba borrado igual — el proyecto volvia a su version anterior PERO sin
                ' su fisica. Ahora se respalda antes de borrar y el rollback lo recrea con sus atributos.
                BSA_BA2_Library_DLL.EscrituraEnElLugar.BorrarDelLote(smpXmlPath, lote)
            End If
        End If

        ShapeDataLoaded = False
        LastShapeDataSignature = ""
        Unreadable_NIF = False
        Return True
    End Function

End Class
Public Class Shape_class
    Implements IRenderableShape

    ''' <summary>Atributo booleano del <c>&lt;Shape&gt;</c> con la semántica de <c>BoolAttribute</c> de
    ''' tinyxml2, que es el que usa <c>SliderSet.cpp:255-257</c>: ausente ⇒ el default; no parseable ⇒
    ''' el default (no tira); y acepta <c>true/false</c> y también <c>1/0</c>.</summary>
    Private Function AtributoBooleano(nombre As String, porDefecto As Boolean) As Boolean
        If IsNothing(Nodo) OrElse IsNothing(Nodo.Attributes(nombre)) Then Return porDefecto
        Dim v = Nodo.Attributes(nombre).Value
        If String.IsNullOrWhiteSpace(v) Then Return porDefecto
        Dim parsed As Boolean
        If Boolean.TryParse(v, parsed) Then Return parsed
        Select Case v.Trim()
            Case "1" : Return True
            Case "0" : Return False
        End Select
        Return porDefecto
    End Function

    ''' <summary>Ver <see cref="IRenderableShape.LockNormals"/>. Default false, el del canónico.</summary>
    Public ReadOnly Property LockNormals As Boolean Implements IRenderableShape.LockNormals
        Get
            Return AtributoBooleano("LockNormals", False)
        End Get
    End Property

    ''' <summary>Ver <see cref="IRenderableShape.SmoothSeamNormals"/>. Default true, el del canónico.</summary>
    Public ReadOnly Property SmoothSeamNormals As Boolean Implements IRenderableShape.SmoothSeamNormals
        Get
            Return AtributoBooleano("SmoothSeamNormals", True)
        End Get
    End Property

    ''' <summary>Ver <see cref="IRenderableShape.OccluderConDispositivo"/>. WM previsualiza una pieza suelta, SIN
    ''' actor: no hay tabla de biped, así que el slot occluder está vacío y el estado del motor con los dos
    ''' punteros nulos es False. S5 F4.4: en la vista suelta el resolver de la puesta no corre (SegmentVisibilityLaw).</summary>
    Public Property OccluderConDispositivo As Boolean = False Implements IRenderableShape.OccluderConDispositivo

    ''' <summary>S5 F2.1, see <see cref="IRenderableShape.ActorAssembly"/>: Wardrobe Manager previews loose pieces, without an actor
    ''' (P-1 of S5, decided 14-nov), so every project shape is Loose; between the NIFs, the host's order (D-S5-2).</summary>
    Public Property ActorAssembly As ActorAssembly = ActorAssembly.Loose Implements IRenderableShape.ActorAssembly
    ''' <summary>S5 F7g (D-S5-20): a project shape is loose (no connect point mounts it): always Nothing.</summary>
    Public Property ConnectPointMount As ConnectPointMount Implements IRenderableShape.ConnectPointMount
    ''' <summary>Ola SSE S6 3.5b (IRenderableShape.EngineDynamicLoad): a project shape is loose (the biped puts nothing on): always Nothing.</summary>
    Public Property EngineDynamicLoad As Boolean? Implements IRenderableShape.EngineDynamicLoad

    ''' <summary>Ver <see cref="IRenderableShape.OccluderSlotMask"/>. WM previsualiza una pieza suelta, SIN actor: no hay RACE de la que leer el
    ''' campo, asi que vale 0 (la raza no reserva ninguno). S5 F4.4 (P-1, decision del usuario 14-nov-2026; fo4_suelta_re 1.3): el juego no
    ''' oculta NINGUN segmento de una pieza suelta - tampoco el 160 del antebrazo -, asi que WM dibuja el 60 y el 160 (antes este valor era
    ''' <c>BipedSlots.SlotBitPipboy</c> y ocultaba el 160 de 137 NIF del corpus, fo4_suelta_re 3). La vista suelta no corre el resolver de la
    ''' puesta (SegmentVisibilityLaw, Not GameAttachLaw.IsActorPiece: rev-109).</summary>
    Public Property OccluderSlotMask As UInteger = 0UI Implements IRenderableShape.OccluderSlotMask

    ''' <summary>Ver <see cref="IRenderableShape.OcclusionAsWornItem"/>. Nadie la lleva puesta (False): sin actor no hay dueño de slot
    ''' contra el cual comparar, así que ninguna partición puede desaparecer por "nadie ocupa su slot".</summary>
    Public Property OcclusionAsWornItem As Boolean = False Implements IRenderableShape.OcclusionAsWornItem

    Public Property Nodo As XmlNode
    Public Property ParentSliderSet As SliderSet_Class
    Public Property MorphDiffs() As Dictionary(Of String, List(Of MorphData))

    Sub New(ByRef el As XmlNode, ByRef Sliderset As SliderSet_Class)
        Nodo = el
        ParentSliderSet = Sliderset
    End Sub
    Sub New(Name As String, ByRef Sliderset As SliderSet_Class)
        Dim shapeNode As XmlElement = Sliderset.ParentOSP.xml.CreateElement("Shape")
        shapeNode.SetAttribute("target", Name)
        shapeNode.InnerText = Name
        Nodo = shapeNode
        Sliderset.Nodo.AppendChild(Nodo)
        ParentSliderSet = Sliderset
    End Sub

    ' --- IRenderableShape Implementation ---
    Public ReadOnly Property IR_ShapeName As String Implements IRenderableShape.ShapeName
        Get
            Return Nombre
        End Get
    End Property
    Public ReadOnly Property IR_ShapeTarget As String Implements IRenderableShape.ShapeTarget
        Get
            Return Target
        End Get
    End Property
    Public ReadOnly Property IR_ShapeIndex As Integer Implements IRenderableShape.ShapeIndex
        Get
            Return ParentSliderSet.Shapes.IndexOf(Me)
        End Get
    End Property
    Public ReadOnly Property IR_NifContent As Nifcontent_Class_Manolo Implements IRenderableShape.NifContent
        Get
            Return ParentSliderSet.NIFContent
        End Get
    End Property
    Public ReadOnly Property IR_NifShape As INiShape Implements IRenderableShape.NifShape
        Get
            Return RelatedNifShape
        End Get
    End Property

    ''' <summary>
    ''' Polymorphic geometry adapter for the BSTriShape backing this shape.  BodySlide outfits
    ''' are always BSTriShape so the factory always returns a BSTriShapeGeometry, but we keep
    ''' the IShapeGeometry abstraction here so SkinningHelper can stay polymorphic.
    ''' Cached lazily — resets when RelatedNifShape returns a new instance (e.g. after
    ''' UnloadShapeData clears the NIF and a fresh load assigns the blocks again).
    ''' </summary>
    Private _cachedGeometry As IShapeGeometry
    Private _cachedGeometryFor As INiShape
    Public ReadOnly Property IR_Geometry As IShapeGeometry Implements IRenderableShape.Geometry
        Get
            Dim current As INiShape = RelatedNifShape
            If current Is Nothing Then Return Nothing
            If _cachedGeometry Is Nothing OrElse Not Object.ReferenceEquals(_cachedGeometryFor, current) Then
                _cachedGeometry = ShapeGeometryFactory.[For](current, ParentSliderSet.NIFContent)
                _cachedGeometryFor = current
            End If
            Return _cachedGeometry
        End Get
    End Property
    Public ReadOnly Property IR_NifSkin As INiSkin Implements IRenderableShape.NifSkin
        Get
            Return RelatedNifSkin
        End Get
    End Property
    Public ReadOnly Property IR_NifShader As INiShader Implements IRenderableShape.NifShader
        Get
            Return RelatedNifShader
        End Get
    End Property
    Public ReadOnly Property IR_ShapeBones As IReadOnlyList(Of NiNode) Implements IRenderableShape.ShapeBones
        Get
            Return RelatedBones
        End Get
    End Property
    Public ReadOnly Property IR_ShapeBoneTransforms As IReadOnlyList(Of Transform_Class) Implements IRenderableShape.ShapeBoneTransforms
        Get
            Return RelatedBoneTransforms
        End Get
    End Property
    Public ReadOnly Property IR_ShapeMaterial As Nifcontent_Class_Manolo.RelatedMaterial_Class Implements IRenderableShape.ShapeMaterial
        Get
            Return RelatedMaterial
        End Get
    End Property
    ''' <summary>Ver <see cref="IRenderableShape.IsHelperShape"/> para la ley y las fuentes canónicas.
    ''' ⛔ NO reemplaza a los guards de <c>IsNothing(shap.RelatedNifShader)</c> del plan de clonado:
    ''' ésos preguntan "¿puedo LEER el shader?" y una shape con bit0 y material válido SÍ tiene que
    ''' entrar al plan, o el mod construido queda apuntando al material de la BA2 vanilla.</summary>
    Public ReadOnly Property IR_IsHelperShape As Boolean Implements IRenderableShape.IsHelperShape
        Get
            Return NifSceneVisibility.HelperParaElMotor(Me)
        End Get
    End Property
    ''' <summary>Ver <see cref="IRenderableShape.IsHiddenInFile"/>: lo que editan «Convert to renderable» y «Make helper».</summary>
    Public ReadOnly Property IR_IsHiddenInFile As Boolean Implements IRenderableShape.IsHiddenInFile
        Get
            Return NifSceneVisibility.OcultaEnElArchivo(RelatedNifShape, RelatedNifShader)
        End Get
    End Property
    ' --- End IRenderableShape Implementation ---

    Public ReadOnly Property HasPhysics As Boolean Implements IRenderableShape.HasPhysics
        Get
            ' SSE can have BSClothExtraData (vanilla Havok) AND/OR sidecar HDT-SMP XML
            If Not String.IsNullOrEmpty(ParentSliderSet.PhysicsXmlContent) Then Return True
            If IsNothing(ParentSliderSet.NIFContent) Then Return False
            If IsNothing(ParentSliderSet.NIFContent.Blocks) Then Return False
            Return ParentSliderSet.NIFContent.Blocks.Any(Function(pf) pf.GetType Is GetType(BSClothExtraData))
        End Get
    End Property

    Public Property Datafolder As List(Of String)
        Get
            If IsNothing(Nodo.Attributes("DataFolder")) Then Return stringArray.ToList
            Return Nodo.Attributes("DataFolder").Value.Split(";").ToList
        End Get
        Set(value As List(Of String))
            If value.Count = 0 Then
                If Not IsNothing(Nodo.Attributes("DataFolder")) Then Nodo.Attributes.Remove(Nodo.Attributes("DataFolder"))
            Else
                If IsNothing(Nodo.Attributes("DataFolder")) Then
                    Dim attr As XmlAttribute = ParentSliderSet.ParentOSP.xml.CreateAttribute("DataFolder")
                    attr.Value = String.Join(";", value)
                    Nodo.Attributes.Append(attr)
                Else
                    Nodo.Attributes("DataFolder").Value = String.Join(";", value)
                End If
            End If
        End Set
    End Property
    Public ReadOnly Property IsExternal As Boolean
        Get
            Return (Datafolder.Count > 1 OrElse (Datafolder(0) <> ""))
        End Get
    End Property

    Public ReadOnly Property IsSafeReference As Boolean
        Get
            If Datafolder.First.Equals("CBBE", StringComparison.OrdinalIgnoreCase) Then Return True
            If Datafolder.First.Equals("Body - References", StringComparison.OrdinalIgnoreCase) Then Return True
            Return False
        End Get
    End Property
    Public ReadOnly Property IsReference As Boolean
        Get
            If IsExternal AndAlso ParentSliderSet.Shapes.Where(Function(pf) pf.IsExternal).Count = 1 Then Return True
            Return IsExternal And HasExternalSliders
        End Get
    End Property

    ''' <summary>The engine's skin: the block's skin link (EngineSkinLaw.HasSkin, skin sin huesos 17-dec-2026) - not the vertex desc's
    ''' Skinned bit, which only lays out the input.</summary>
    Public ReadOnly Property IsSkinned As Boolean Implements IRenderableShape.IsSkinned
        Get
            If IsNothing(RelatedNifShape) Then Return False
            Return EngineSkinLaw.HasSkin(Me.ParentSliderSet.NIFContent, RelatedNifShape)
        End Get
    End Property

    ''' <summary>
    ''' The underlying NIF shape this WM Shape_class wraps.  Returns INiShape (polymorphic):
    ''' BodySlide outfits are typically BSTriShape but SSE-era NIFs may carry BSSegmented /
    ''' BSLOD / NiTriShape / NiTriStrips, all of which now flow through zap/split via the
    ''' IShapeGeometry adapter (ShapeGeometryFactory).  Callers that need BSTriShape-specific
    ''' fields (Editor_Form weight viz, MergeShapesHelper packed VertexData concat) must
    ''' TryCast and gracefully degrade for non-BS shapes.
    ''' </summary>
    Public ReadOnly Property RelatedNifShape As INiShape
        Get
            Return Me.ParentSliderSet.BloqueDe(Me)
        End Get
    End Property

    ''' <summary>This shape's block in the loaded NIF. Only its SliderSet writes and reads it (SliderSet_Class.AsignarBloques); everybody else reads
    ''' <see cref="RelatedNifShape"/>.</summary>
    Friend BloqueDelNif As INiShape

    Public Property ShowTexture As Boolean = True Implements IRenderableShape.ShowTexture
    Public Property ShowMask As Boolean = False Implements IRenderableShape.ShowMask
    Public Property ShowWeight As Boolean = False Implements IRenderableShape.ShowWeight
    Public Property ShowVertexColor As Boolean = True Implements IRenderableShape.ShowVertexColor
    Public Property RenderHide As Boolean = False Implements IRenderableShape.RenderHide
    Public Property ApplyZaps As Boolean = True Implements IRenderableShape.ApplyZaps
    Public Property Wireframe As Boolean = False Implements IRenderableShape.Wireframe
    Public Property Wirecolor As Color = Color.LightGray Implements IRenderableShape.Wirecolor ' Color Malla
    Public Property WireAlpha As Single = 0.5 Implements IRenderableShape.WireAlpha ' Alpha Malla
    Public Property TintColor As Color = Color.White Implements IRenderableShape.TintColor ' TINTE
    Public Property MaskedVertices As New HashSet(Of Integer)() Implements IRenderableShape.MaskedVertices

    ''' <summary>The material of this shape's block (Nifcontent_Class_Manolo.MaterialDe); Nothing without one, which the render, that reads it each
    ''' frame through ShapeMaterial, takes as an empty material (MaterialData.MaterialBase).</summary>
    Public ReadOnly Property RelatedMaterial As Nifcontent_Class_Manolo.RelatedMaterial_Class
        Get
            Return Me.ParentSliderSet.NIFContent.MaterialDe(RelatedNifShape)
        End Get
    End Property

    Public ReadOnly Property RelatedNifShader As INiShader
        Get
            Return Me.ParentSliderSet.NIFContent.GetShader(RelatedNifShape)
        End Get
    End Property

    Public ReadOnly Property RelatedNifSkin As INiSkin
        Get
            If IsNothing(RelatedNifShape) Then Return Nothing
            If IsNothing(RelatedNifShape.SkinInstanceRef) OrElse RelatedNifShape.SkinInstanceRef.Index = -1 Then Return Nothing
            ' a link to no block of the file is no skin (EngineSkinLaw.HasSkin), not an exception
            Return TryCast(Me.ParentSliderSet.NIFContent.GetBlock(RelatedNifShape.SkinInstanceRef), INiSkin)
        End Get
    End Property

    ''' <summary>The bind of each bone as the file has it (EngineSkinLaw.BoneDataTransforms, the one reading of every host; a data link
    ''' that names no block is no list, not an exception: skin sin huesos 17-dec-2026).</summary>
    Public ReadOnly Property RelatedBoneTransforms As List(Of Transform_Class)
        Get
            Return EngineSkinLaw.BoneDataTransforms(Me.ParentSliderSet.NIFContent, RelatedNifSkin)
        End Get
    End Property

    Public ReadOnly Property RelatedBones As List(Of NiNode)
        Get
            ' skin sin huesos (17-dec-2026): the links that name a node (EngineSkinLaw.ResolvedBones, the one reading of every host); a link that
            ' names none is not an exception: the render does not draw the shape and says why (EngineSkinLaw.BonesVerdictOf)
            Return EngineSkinLaw.ResolvedBones(Me.ParentSliderSet.NIFContent, RelatedNifSkin)
        End Get
    End Property
    Public ReadOnly Property Related_Slider_data As IEnumerable(Of Slider_Data_class)
        Get
            Return Me.ParentSliderSet.Sliders.SelectMany(Function(pf) pf.Datas).Where(Function(pf) pf.RelatedShape Is Me)
        End Get
    End Property
    ''' <summary>
    ''' Sliders que afectan a esta shape. Deduplica por NOMBRE (OrdinalIgnoreCase), no por referencia:
    ''' <see cref="MorphDiffs"/> se indexa por nombre con ese mismo comparador, así que dos
    ''' Slider_class distintos que difirieran sólo en caja ("Belly"/"belly") leían la MISMA lista de
    ''' deltas y la aplicaban DOS VECES, cada uno con su peso.
    ''' </summary>
    Public ReadOnly Property Related_Sliders As IEnumerable(Of Slider_class)
        Get
            Return Me.ParentSliderSet.Sliders.SelectMany(Function(pf) pf.Datas).
                Where(Function(pf) pf.RelatedShape Is Me).
                Select(Function(pf) pf.ParentSlider).
                GroupBy(Function(sl) sl.Nombre, StringComparer.OrdinalIgnoreCase).
                Select(Function(g) g.First())
        End Get
    End Property

    ''' <summary>The .osp and the .osd keep the slider data by shape name: with two shapes of one name it is the first's, and the other cannot have any
    ''' (Slider_Data_class.RelatedShape).</summary>
    Friend ReadOnly Property SusDatosPorNombre As Boolean
        Get
            Return Me.ParentSliderSet.GetShapeByTargetCached(Me.Target) Is Me
        End Get
    End Property

    ''' <summary>The project has external slider data of this shape (<see cref="SusDatosPorNombre"/>).</summary>
    Public ReadOnly Property HasExternalSliders As Boolean
        Get
            Return SusDatosPorNombre AndAlso Me.ParentSliderSet.GetShapeHasExternalCached(Me.Target)
        End Get
    End Property
    ''' <summary>The project has local slider data of this shape (<see cref="SusDatosPorNombre"/>).</summary>
    Public ReadOnly Property HasLocalSliders As Boolean
        Get
            Return SusDatosPorNombre AndAlso Me.ParentSliderSet.GetShapeHasLocalCached(Me.Target)
        End Get
    End Property
    Public ReadOnly Property HasMixedSliders As Boolean
        Get
            Return HasLocalSliders And HasExternalSliders
        End Get
    End Property
    ''' <summary>Ausente ⇒ el TEXTO del <c>&lt;Shape&gt;</c>, como
    ''' <c>if (shape.targetShape.empty()) shape.targetShape = shapeText;</c> (SliderSet.cpp).
    ''' Sin el guard esto tiraba NRE con un .osp que no lo trajera.</summary>
    Public Property Target As String
        Get
            Dim attr = Nodo.Attributes("target")
            If IsNothing(attr) OrElse String.IsNullOrEmpty(attr.Value) Then Return Nombre
            Return attr.Value
        End Get
        Set(value As String)
            ' Ausente se CREA (un .osp sin target es legal: el getter cae al texto); antes tiraba NRE.
            DirectCast(Nodo, XmlElement).SetAttribute("target", value)
        End Set
    End Property
    Public Property Nombre As String
        Get
            Return Nodo.FirstChild.Value
        End Get
        Set(value As String)
            Nodo.FirstChild.Value = value
        End Set
    End Property

    Private _gameAttach As GameAttachKind = GameAttachKind.Unknown
    ''' <summary>Ola 7b, see <see cref="IRenderableShape.GameAttach"/>: Unknown. A project is a NIF and its sliders: nothing in it says how the game
    ''' uses the model (clothing, a body, an object), and Wardrobe Manager does not guess it (user decision D-S5-19 of 23-nov-2026: "Todo lo que
    ''' asuma que es ropa, no lo hagas. Es como el archivo"). The piece is loose (ActorAssembly) and drawn as its file. The project's source NIF
    ''' still decides a Fallout 4 *_faceBones.nif (GameAttachLaw.Resolve).</summary>
    Public Property GameAttach As GameAttachKind Implements IRenderableShape.GameAttach
        Get
            Return GameAttachLaw.Resolve(ParentSliderSet?.SourceFileFullPath, IR_NifContent, _gameAttach)
        End Get
        Set(value As GameAttachKind)
            _gameAttach = value
        End Set
    End Property

    Private _CoberedSlotsMask As UInteger = 0F
    Public Property CoveredSlotsMask As UInteger Implements IRenderableShape.CoveredSlotsMask
        Get
            Return _CoberedSlotsMask
        End Get
        Set(value As UInteger)
            _CoberedSlotsMask = value
        End Set
    End Property

    ''' <summary>Render-only LooksMenu overlay/tattoo layers. Wardrobe_Manager never sets this, so it
    ''' stays Nothing and the lib's overlay pass is a no-op for WM shapes (the no-overlay path).</summary>
    Public Property OverlayLayers As IReadOnlyList(Of OverlayMaterialLayer) = Nothing Implements IRenderableShape.OverlayLayers

    Private Shared ReadOnly stringArray As String() = {""}
End Class
Public Class Slider_class
    Public Property Nodo As XmlNode
    Public Property ParentSliderSet As SliderSet_Class

    Public Property Datas As New List(Of Slider_Data_class)

    ''' <summary>Los otros &lt;Slider&gt; del .osp con este nombre, que la app lee como este (SliderSet_Class.FusionaSlidersHomonimos). A cada uno le quedan
    ''' en <see cref="Datas"/> los datos descartados; los tomados estan en los de este, con su nodo donde estaba.</summary>
    Friend ReadOnly Property Repetidos As New List(Of Slider_class)

    ''' <summary>Los datos de este slider y los que se descartaron de sus repetidos: todo lo que el .osp dice de el.</summary>
    Friend Iterator Function DatasDelOsp() As IEnumerable(Of Slider_Data_class)
        For Each d In Datas : Yield d : Next
        For Each s In Repetidos
            For Each d In s.Datas : Yield d : Next
        Next
    End Function

    Sub New(ByRef el As XmlNode, ByRef Sliderset As SliderSet_Class)
        Nodo = el
        ParentSliderSet = Sliderset
        Lee_Data()
    End Sub
    Sub New(Name As String, ByRef Sliderset As SliderSet_Class, tipo As FO4_Base_Library.TriMorphType)
        Dim SliderNode As XmlElement = Sliderset.ParentOSP.xml.CreateElement("Slider")
        SliderNode.SetAttribute("invert", "false")
        SliderNode.SetAttribute("default", "0")
        SliderNode.SetAttribute("name", Name)
        Nodo = SliderNode
        Sliderset.Nodo.AppendChild(Nodo)
        ParentSliderSet = Sliderset
        ' ⛔ VA DESPUES de Nodo y ParentSliderSet, no antes. El setter de IsUV escribe el atributo
        ' sobre `Nodo` y crea el XmlAttribute con `Me.ParentSliderSet.ParentOSP.xml`: con los dos
        ' todavia en Nothing tiraba NullReferenceException en el PRIMER morph UV. El importador
        ' tri→OSD (CreatefromNif_Form.Read_selected) envuelve el doble loop de shapes/morphs en un
        ' solo Try mudo, asi que esa excepcion abortaba la importacion ENTERA — se perdian tambien
        ' los morphs de POSICION posteriores, no solo el UV. Un .tri sin seccion UV no lo disparaba
        ' nunca, que es por que sobrevivio.
        If tipo = FO4_Base_Library.TriMorphType.UV Then Me.IsUV = True
    End Sub

    Public Sub Lee_Data()
        Datas.Clear()
        Dim newdat As Slider_Data_class
        For Each Dat As XmlNode In Nodo.SelectNodes("Data")
            newdat = New Slider_Data_class(Dat, Me)
            Datas.Add(newdat)
        Next
    End Sub
    Public Property Nombre As String
        Get
            Return Nodo.Attributes("name").Value
        End Get
        Set(value As String)
            Nodo.Attributes("name").Value = value
        End Set
    End Property

    ''' <summary>
    ''' Un atributo numerico del .osp con la ley del canonico (<c>FloatAttribute</c> de tinyxml2):
    ''' ausente O NO PARSEABLE ⇒ <b>0</b>, nunca una excepcion.
    ''' ⛔ Antes era <c>Single.Parse</c>, que ante un valor corrupto lanzaba FormatException desde
    ''' dentro de un getter que se llama desde los <c>Parallel.ForEach</c> por shape ⇒ el proyecto
    ''' entero se caia donde BodySlide lee 0 y sigue.
    ''' (Diferencia residual sin exhibir: tinyxml2 usa <c>sscanf("%f")</c>, que acepta basura DETRAS
    ''' del numero — <c>"12abc"</c> le da 12 y aca da 0. El corpus no tiene ningun valor no numerico.)
    ''' </summary>
    Friend Shared Function AtributoNumerico(nodo As XmlNode, nombre As String) As Single
        Dim attr = nodo.Attributes(nombre)
        If IsNothing(attr) Then Return 0
        Dim v As Single
        If Not Single.TryParse(attr.Value, Globalization.NumberStyles.Float,
                               System.Globalization.CultureInfo.InvariantCulture, v) Then Return 0
        Return v
    End Function

    ''' <summary>
    ''' Un atributo booleano del .osp, con la ley EXACTA del canonico
    ''' (<c>StringsEqualNInsens(attr, "true", 4)</c>, SliderData.cpp + StringStuff.cpp):
    ''' ausente ⇒ False, y presente ⇒ True solo si sus PRIMEROS 4 caracteres son "true" sin
    ''' distinguir caja. O sea <c>"True"</c> y <c>"TRUExyz"</c> son True, y ⛔ <c>"1"</c> es
    ''' <b>False</b>, igual que <c>"tru"</c> o <c>"yes"</c>.
    '''
    ''' ⛔ Esto NO es lo que hacian los getters. <c>Return Nodo.Attributes("zap").Value</c> con
    ''' Option Strict Off pasa por <c>Conversions.ToBoolean(String)</c>, que da True para
    ''' <c>"1"</c> (el canonico da False) y <b>LANZA InvalidCastException</b> con cualquier
    ''' valor que no sea numerico ni true/false — <c>"yes"</c> volteaba el proyecto entero a
    ''' ilegible donde BodySlide simplemente lee False. Y <c>Islocal</c> comparaba
    ''' <c>= "true"</c> con Option Compare Binary, o sea case-SENSITIVE: <c>local="True"</c>
    ''' daba False y el .osd se buscaba en la carpeta equivocada.
    '''
    ''' ⚠️ El corpus no puede exhibir nada de esto: los 4.710 sliderSets del disco escriben
    ''' estos atributos solo en minusculas, y <c>clamp</c> no aparece NUNCA. El gate es sintetico.
    ''' </summary>
    Friend Shared Function AtributoBooleano(nodo As XmlNode, nombre As String) As Boolean
        Dim attr = nodo.Attributes(nombre)
        If IsNothing(attr) Then Return False
        Dim v = attr.Value
        If v Is Nothing OrElse v.Length < 4 Then Return False
        Return String.Compare(v, 0, "true", 0, 4, StringComparison.OrdinalIgnoreCase) = 0
    End Function

    Public Property Invert As Boolean
        Get
            ' Atributo ausente => False, igual que `if (element->Attribute("invert")) ... else
            ' bInvert = false;` de SliderData::LoadSliderData. Sin el guard esto tiraba NRE con
            ' cualquier .osp que no lo trajera (BodySlide siempre lo escribe, pero un archivo
            ' hecho a mano o de terceros no tiene por que).
            Return Slider_class.AtributoBooleano(Nodo, "invert")
        End Get
        Set(value As Boolean)
            Dim attr = Nodo.Attributes("invert")
            If IsNothing(attr) Then
                attr = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("invert")
                Nodo.Attributes.Append(attr)
            End If
            attr.Value = If(value, "true", "false")
        End Set
    End Property

    ''' <summary>
    ''' Nombres de los zaps ENCADENADOS a este. Cuando este zap sale de su estado por defecto,
    ''' el default de cada uno de estos se INVIERTE (100 - x).
    ''' Canonico <c>SliderData::LoadSliderData</c> (SliderData.cpp):
    ''' <code>if (bZap) { wxStringTokenizer tokenizer(element->Attribute("zaptoggles"), ";"); ... }</code>
    ''' Solo se lee si el slider es ZAP, y wxStringTokenizer en su modo por defecto DESCARTA los
    ''' tokens vacios - por eso el <c>";"</c> final que escribe SliderSet.cpp no produce
    ''' un nombre vacio. Medido en el disco: 159 sliders con <c>zaptoggles</c> en 59 sliderSets,
    ''' CBBE incluido ("Remove Top" -> "TopZap;" -> "Backpack Support;").
    ''' </summary>
    Public ReadOnly Property ZapToggles As String()
        Get
            If Not IsZap Then Return Array.Empty(Of String)()
            Dim attr = Nodo.Attributes("zaptoggles")
            If IsNothing(attr) OrElse String.IsNullOrEmpty(attr.Value) Then Return Array.Empty(Of String)()
            Return attr.Value.Split(";"c).Where(Function(t) t.Length > 0).ToArray()
        End Get
    End Property

    ''' <summary>
    ''' Estado EN MEMORIA del pre-pase de <see cref="ZapToggles"/>: True = el default de este slider
    ''' esta invertido para esta construccion. El canonico muta <c>defBigValue</c>/<c>defSmallValue</c>
    ''' del slider (BodySlideApp.cpp), pero ahi <c>currentSet</c> es una COPIA que se tira al
    ''' terminar el build. Aca el default vive en el XML del .osp, asi que escribirlo persistiria el
    ''' flip en el archivo del usuario: se guarda aparte y lo lee <see cref="EffectiveDefault"/>.
    ''' </summary>
    Public Property ZapToggleFlipped As Boolean = False

    ''' <summary>
    ''' Default del slider DESPUES del pre-pase de zapToggles - es el que hay que usar en todo lo que
    ''' decida geometria. El canonico invierte con <c>100.0f - def</c>, sin clamp: un default fuera de
    ''' [0,100] se refleja igual.
    ''' </summary>
    Public ReadOnly Property EffectiveDefault(size As WM_Config.SliderSize) As Single
        Get
            Dim d = Default_Setting(size)
            If ZapToggleFlipped Then Return 100.0F - d
            Return d
        End Get
    End Property

    ''' <summary>
    ''' Default del slider para un peso. El despacho es por <c>GenWeights</c>, NO por juego —
    ''' es lo que hace <c>SliderData::LoadSliderData</c> (SliderData.cpp), que es quien define el
    ''' formato:
    ''' <code>
    ''' if (genWeights) { defBigValue = FloatAttribute("big"); defSmallValue = FloatAttribute("small"); }
    ''' else            { float d = FloatAttribute("default"); defBigValue = d; defSmallValue = d; }
    ''' </code>
    ''' Sin genWeights, big y small son EL MISMO valor (<c>default</c>), y el escritor confirma la
    ''' simetría: <c>SetAttribute("default", (int)slider.defBigValue)</c> (SliderSet.cpp).
    '''
    ''' Despachar por juego rompía los sliderSets de SSE SIN genWeights: WM leía <c>big</c>/<c>small</c>,
    ''' que en esos archivos no existen, y devolvía 0 para todos sus sliders.
    ''' Medido sobre 4.510 sliderSets del disco: FO4 GenWeights=false → 199.488 sliders, TODOS con
    ''' <c>default</c> y ninguno con <c>big</c>; SSE GenWeights=false → 60 sets y 6.480 sliders con
    ''' <c>default</c> que se leían como 0; SSE GenWeights=true → 56.818, todos con <c>big</c>.
    ''' </summary>
    Public Property Default_Setting(size As WM_Config.SliderSize) As Single
        Get
            If ParentSliderSet IsNot Nothing AndAlso ParentSliderSet.GenWeights Then
                Return Default_Setting_PorPeso(size)
            End If
            Return Default_Setting_Unico
        End Get
        Set(value As Single)
            If ParentSliderSet IsNot Nothing AndAlso ParentSliderSet.GenWeights Then
                Default_Setting_PorPeso(size) = value
            Else
                Default_Setting_Unico = value
            End If
        End Set
    End Property

    ''' <summary>Rama SIN <c>GenWeights</c>: un unico atributo <c>default</c> para los dos pesos.
    ''' ⛔ No confundir con "la rama de FO4" — asi se llamaba antes y es falso: el despacho no mira el
    ''' juego. Hay sliderSets de SSE sin GenWeights (60 medidos) que caen aca, y un .osp de FO4 con el
    ''' atributo ausente cae en la otra.</summary>
    Public Property Default_Setting_Unico As Single
        Get
            Return Slider_class.AtributoNumerico(Nodo, "default")
        End Get
        Set(value As Single)
            If IsNothing(Nodo.Attributes("default")) Then
                Dim attr As XmlAttribute = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("default")
                attr.Value = 0
                Nodo.Attributes.Append(attr)
            End If
            Nodo.Attributes("default").Value = value.ToString(System.Globalization.CultureInfo.InvariantCulture)
        End Set
    End Property
    ''' <summary>Rama CON <c>GenWeights</c>: un valor por peso, atributos <c>big</c> y <c>small</c>.</summary>
    Public Property Default_Setting_PorPeso(size As WM_Config.SliderSize) As Single
        Get
            If size = WM_Config.SliderSize.Small Then
                Return Default_Small_Value
            Else
                Return Default_Big_Value
            End If
        End Get
        Set(value As Single)
            If size = WM_Config.SliderSize.Small Then
                Default_Small_Value = value
            Else
                Default_Big_Value = value
            End If
        End Set
    End Property
    Public Property Default_Big_Value As Single
        Get
            Return Slider_class.AtributoNumerico(Nodo, "big")
        End Get
        Set(value As Single)
            If IsNothing(Nodo.Attributes("big")) Then
                Dim attr As XmlAttribute = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("big")
                attr.Value = 0
                Nodo.Attributes.Append(attr)
            End If
            Nodo.Attributes("big").Value = value.ToString(System.Globalization.CultureInfo.InvariantCulture)
        End Set
    End Property
    Public Property Default_Small_Value As Single
        Get
            Return Slider_class.AtributoNumerico(Nodo, "small")
        End Get
        Set(value As Single)
            If IsNothing(Nodo.Attributes("small")) Then
                Dim attr As XmlAttribute = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("small")
                attr.Value = 0
                Nodo.Attributes.Append(attr)
            End If
            Nodo.Attributes("small").Value = value.ToString(System.Globalization.CultureInfo.InvariantCulture)
        End Set
    End Property

    Private _Current As Single = 0
    ''' <summary>Valor del slider resuelto para el peso BIG. Los ZAPS se deciden SIEMPRE con este,
    ''' nunca con Current_Setting: BodySlide llena `zapIdxAll` solo en la rama `vbig` y aplica ese
    ''' mismo conjunto a los dos pesos. Lo setea SetPreset.</summary>
    Public Property Zap_Setting_Big As Single

    Public Property Current_Setting As Single
        Get
            Return _Current
        End Get
        Set(value As Single)
            _Current = value
        End Set
    End Property

    Public Property IsZap As Boolean
        Get
            Return Slider_class.AtributoBooleano(Nodo, "zap")
        End Get
        Set(value As Boolean)
            If value = False Then
                If Not IsNothing(Nodo.Attributes("zap")) Then Nodo.Attributes.RemoveNamedItem("zap")
            Else
                If IsNothing(Nodo.Attributes("zap")) Then
                    Dim attr As XmlAttribute = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("zap")
                    attr.Value = "true"
                    Nodo.Attributes.Append(attr)
                Else
                    Nodo.Attributes("zap").Value = "true"
                End If
            End If

        End Set
    End Property
    Public Property IsClamp As Boolean
        Get
            Return Slider_class.AtributoBooleano(Nodo, "clamp")
        End Get
        Set(value As Boolean)
            If value = False Then
                If Not IsNothing(Nodo.Attributes("clamp")) Then Nodo.Attributes.RemoveNamedItem("clamp")
            Else
                If IsNothing(Nodo.Attributes("clamp")) Then
                    Dim attr As XmlAttribute = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("clamp")
                    attr.Value = "true"
                    Nodo.Attributes.Append(attr)
                Else
                    Nodo.Attributes("clamp").Value = "true"
                End If
            End If

        End Set
    End Property
    Public Property IsUV As Boolean
        Get
            Return Slider_class.AtributoBooleano(Nodo, "uv")
        End Get
        Set(value As Boolean)
            If value = False Then
                If Not IsNothing(Nodo.Attributes("uv")) Then Nodo.Attributes.RemoveNamedItem("uv")
            Else
                If IsNothing(Nodo.Attributes("uv")) Then
                    Dim attr As XmlAttribute = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("uv")
                    attr.Value = "true"
                    Nodo.Attributes.Append(attr)
                Else
                    Nodo.Attributes("uv").Value = "true"
                End If
            End If

        End Set
    End Property

    Public Property IsManoloFix As Boolean
        Get
            Return Slider_class.AtributoBooleano(Nodo, "manolofix")
        End Get
        Set(value As Boolean)
            If value = False Then
                If Not IsNothing(Nodo.Attributes("manolofix")) Then Nodo.Attributes.RemoveNamedItem("manolofix")
            Else
                If IsNothing(Nodo.Attributes("manolofix")) Then
                    Dim attr As XmlAttribute = Me.ParentSliderSet.ParentOSP.xml.CreateAttribute("manolofix")
                    attr.Value = "true"
                    Nodo.Attributes.Append(attr)
                Else
                    Nodo.Attributes("manolofix").Value = "true"
                End If
            End If

        End Set
    End Property
End Class

Public Class Slider_Data_class
    Public Property Nodo As XmlNode
    Public Property ParentSlider As Slider_class

    Sub New(ByRef el As XmlNode, ByRef Slider As Slider_class)
        Nodo = el
        ParentSlider = Slider
    End Sub
    Sub New(datnombre As String, ByRef Slider As Slider_class, Shapename As String, fileosd As String)
        Dim SliderNode As XmlElement = Slider.ParentSliderSet.ParentOSP.xml.CreateElement("Data")
        SliderNode.SetAttribute("name", datnombre)
        SliderNode.SetAttribute("target", Shapename)
        SliderNode.SetAttribute("local", "true")
        SliderNode.InnerText = fileosd + "\" + Shapename.Replace(":", "_") + Slider.Nombre
        Nodo = SliderNode
        Slider.Nodo.AppendChild(Nodo)
        ParentSlider = Slider
    End Sub

    ''' <summary>Ausente ⇒ el nombre del SLIDER que lo contiene, como
    ''' <c>else tmpDataFile.dataName = name;</c> (SliderData.cpp). Sin el guard tiraba NRE.</summary>
    Public Property Nombre As String
        Get
            Dim attr = Nodo.Attributes("name")
            If IsNothing(attr) Then Return If(ParentSlider?.Nombre, "")
            Return attr.Value
        End Get
        Set(value As String)
            ' Ausente se CREA (el getter cae al nombre del slider); antes tiraba NRE.
            DirectCast(Nodo, XmlElement).SetAttribute("name", value)
        End Set
    End Property

    Public Property Target As String
        Get
            Return Nodo.Attributes("target").Value
        End Get
        Set(value As String)
            DirectCast(Nodo, XmlElement).SetAttribute("target", value)
        End Set
    End Property


    Public Property Islocal As Boolean
        Get
            Return Slider_class.AtributoBooleano(Nodo, "local")
        End Get
        Set(value As Boolean)
            If value = False Then
                If Not IsNothing(Nodo.Attributes("local")) Then Nodo.Attributes.RemoveNamedItem("local")
            Else
                If IsNothing(Nodo.Attributes("local")) Then
                    Dim attr As XmlAttribute = ParentSlider.ParentSliderSet.ParentOSP.xml.CreateAttribute("local")
                    attr.Value = "true"
                    Nodo.Attributes.Append(attr)
                Else
                    Nodo.Attributes("local").Value = "true"
                End If
            End If
        End Set
    End Property
    Public Property FullText As String
        Get
            Return Nodo.FirstChild.Value
        End Get
        Set(value As String)
            Nodo.FirstChild.Value = value
        End Set
    End Property
    Public Property TargetOsd As String
        Get
            Dim parts = FullText.Split("\"c)
            Return parts(0)
        End Get
        Set(value As String)
            FullText = value + "\" + TargetSlider
        End Set
    End Property
    Public Property TargetSlider As String
        Get
            Dim parts = FullText.Split("\"c)
            If parts.Length > 1 Then Return parts(1) Else Return ""
        End Get
        Set(value As String)
            FullText = TargetOsd + "\" + value
        End Set
    End Property
    Public ReadOnly Property RelatedShape As Shape_class
        Get
            Return ParentSlider.ParentSliderSet.GetShapeByTargetCached(Target)
        End Get
    End Property
    Public ReadOnly Property RelatedOSDBlocks As IEnumerable(Of OSD_Block_Class)
        Get
            If Me.Islocal Then
                Return RelatedLocalOSDBlocks
            Else
                Return RelatedExternalOSDBlocks
            End If
        End Get
    End Property

    ''' <summary>
    ''' ⛔ Resuelve SÓLO POR NOMBRE, sin desempatar por archivo — al revés que
    ''' <see cref="RelatedExternalOSDBlocks"/>, que sí lo hace y cuyo doc registra el bug MEDIDO de
    ''' amplitud DOBLE que eso causaba.
    '''
    ''' Es correcto únicamente porque un sliderSet con VARIOS .osd locales no puede tener el mismo
    ''' nombre de bloque en dos de ellos: lo rechaza al cargar
    ''' <see cref="OSD_Class.FindCrossFileBlockNameClash"/>, llamado desde Load_and_Check_Shapedata.
    ''' El invariante vive ALLÁ, no acá. ⛔ Si alguna vez se relaja ese gate, esto se rompe en
    ''' silencio y con el mismo síntoma: los morphs salen sumados dos veces.
    ''' </summary>
    Public ReadOnly Property RelatedLocalOSDBlocks As IEnumerable(Of OSD_Block_Class)
        Get
            If Me.Islocal = False Then Return Enumerable.Empty(Of OSD_Block_Class)()
            Return ParentSlider.ParentSliderSet.GetLocalOsdBlocksByNameCached(Me.Nombre)
        End Get
    End Property
    ''' <summary>
    ''' ⛔ DESEMPATA POR ARCHIVO. El texto de un <c>&lt;Data&gt;</c> es <c>&lt;archivo.osd&gt;\&lt;bloque&gt;</c>:
    ''' el canónico abre ESE archivo y busca el bloque ahí (SliderSet.cpp), así que un homónimo
    ''' en otro <c>.osd</c> no existe para él. WM carga todos los <c>.osd</c> externos del sliderSet en
    ''' UNA lista y los indexaba SÓLO por nombre ⇒ se llevaba los dos y
    ''' <c>WriteMorphTRI</c>/<c>ApplyMorph_CPU</c> los SUMAN ⇒ el morph salía con el DOBLE de amplitud.
    '''
    ''' MEDIDO con el binario de BodySlide sobre <c>CBBE Vanilla - Body - Forsworn (Physics)</c>:
    ''' <c>CBBE\CBBE Body.osd</c> y <c>CBBE Vanilla\Body\Forsworn.osd</c> comparten exactamente 3
    ''' nombres — <c>BaseShapeHRVanillaSSEHi</c>, <c>BaseShapeHR7B Upper</c>,
    ''' <c>BaseShapeHRDoubleMelon</c> — y eran exactamente los 3 morphs (de 288) que salían distintos:
    ''' <c>mult</c> exactamente 2× y, en DoubleMelon, 14 offsets de más (4.262 − 4.248, la unión de los
    ''' dos soportes). El resto del <c>.tri</c> ya era byte-idéntico.
    '''
    ''' Se filtra sólo cuando hay MÁS DE UN candidato: sin colisión de nombres esto devuelve la misma
    ''' lista cacheada, sin alocar, y no cambia un solo byte. Un bloque sin
    ''' <see cref="OSD_Block_Class.SourceOsdFile"/> (creado en memoria) se conserva siempre.
    ''' </summary>
    Public ReadOnly Property RelatedExternalOSDBlocks As IEnumerable(Of OSD_Block_Class)
        Get
            If Me.Islocal Then Return Enumerable.Empty(Of OSD_Block_Class)()
            Dim porNombre = ParentSlider.ParentSliderSet.GetExternalOsdBlocksByNameCached(Me.Nombre)
            Dim lista = TryCast(porNombre, List(Of OSD_Block_Class))
            If lista Is Nothing OrElse lista.Count < 2 Then Return porNombre

            Dim quiero = IO.Path.GetFileName(If(Me.TargetOsd, "")).Trim()
            If quiero.Length = 0 Then Return porNombre
            Dim filtrados = lista.Where(
                Function(b) b IsNot Nothing AndAlso (String.IsNullOrEmpty(b.SourceOsdFile) OrElse
                    String.Equals(b.SourceOsdFile, quiero, StringComparison.OrdinalIgnoreCase))).ToList()
            ' Si el archivo que pide el <Data> no aparece entre los candidatos, no se inventa nada: se
            ' devuelve lo que había, que es el comportamiento previo.
            If filtrados.Count = 0 Then Return porNombre
            Return filtrados
        End Get
    End Property

    ''' <summary>
    ''' If this data is already local, returns its local OSD blocks.
    ''' Otherwise clones the external blocks into the local OSD, marks the data as local,
    ''' and returns the new local blocks. Avoids creating duplicate local blocks by name.
    ''' </summary>
    Public Function MaterializeEditableLocalBlocks() As List(Of OSD_Block_Class)
        If Islocal Then Return RelatedLocalOSDBlocks.ToList()

        Dim sourceBlocks = RelatedExternalOSDBlocks.ToList()
        If sourceBlocks.Count = 0 Then Return New List(Of OSD_Block_Class)()

        Dim sliderSet = ParentSlider.ParentSliderSet
        Dim osdFilename = sliderSet.LocalOsdFileName
        Dim clones As New List(Of OSD_Block_Class)()

        ' A single Data can own MORE THAN ONE external block sharing the same BlockName
        ' (GetExternalOsdBlocksByNameCached returns a List per name — see EnsureShapeDataLookupCacheCore).
        ' Matching local blocks only by name would map several distinct source blocks onto ONE local
        ' block, silently dropping the others' diffs. Claim each existing local block at most once so
        ' every source block gets its own local block; create a fresh clone when none is left to claim.
        Dim claimedLocals As New HashSet(Of OSD_Block_Class)(System.Collections.Generic.ReferenceEqualityComparer.Instance)

        ' ⛔ Un bloque local con el nombre de este dato que ya NOMBRA OTRO <Data> local es de ese otro: reclamarlo hacia
        ' que editar esta shape escribiera en el morph de la otra (y el rename lo renombraba, dejando al otro sin bloque).
        ' Entonces este dato pasa a un nombre UNICO (convencion target_+slider, Check_Unique_DataName) y sus clones nacen
        ' con ese nombre: name, texto y BlockName cambian JUNTOS (el <Data> resuelve sus bloques solo por su name). Un
        ' bloque huerfano (sin dueño) se sigue reclamando como antes. Decision del usuario 3-oct-2026; censo: 0 casos.
        Dim nombreDelDato = Me.Nombre
        Dim tieneOtroDuenio = sliderSet.Sliders.SelectMany(Function(sl) sl.Datas).Any(
            Function(d) d IsNot Me AndAlso d.Islocal AndAlso d.Nombre.Equals(nombreDelDato, StringComparison.OrdinalIgnoreCase))
        If tieneOtroDuenio Then
            nombreDelDato = sliderSet.Check_Unique_DataName(Me.Target.Replace(":", "_"), ParentSlider.Nombre)
        End If

        For Each sourceBlock In sourceBlocks
            Dim existing = If(tieneOtroDuenio, Nothing, sliderSet.OSDContent_Local.Blocks.FirstOrDefault(
                Function(b) b.BlockName.Equals(sourceBlock.BlockName, StringComparison.OrdinalIgnoreCase) AndAlso Not claimedLocals.Contains(b)))
            If existing IsNot Nothing Then
                claimedLocals.Add(existing)
                clones.Add(existing)
            Else
                Dim clone = New OSD_Block_Class(sliderSet.OSDContent_Local) With {.BlockName = If(tieneOtroDuenio, nombreDelDato, sourceBlock.BlockName)}
                clone.DataDiff.AddRange(sourceBlock.SnapshotDiffs())
                clone.RebuildCompactArrays()
                sliderSet.OSDContent_Local.Blocks.Add(clone)
                claimedLocals.Add(clone)
                clones.Add(clone)
            End If
        Next

        Islocal = True
        TargetOsd = osdFilename
        If tieneOtroDuenio Then
            Me.Nombre = nombreDelDato
            Me.TargetSlider = nombreDelDato
        End If
        Return clones
    End Function
    ''' <summary>
    ''' Returns the OSD block that holds (or will hold) the diffs for <paramref name="targetShape"/>
    ''' under <paramref name="slider"/>, materializing externals to local first.
    '''
    ''' Trusts the data-by-target-attribute filter as the single source of truth: the block
    ''' returned is whatever <see cref="MaterializeEditableLocalBlocks"/> produced for the local
    ''' target Data (or the existing local block if already materialized). Only falls back to
    ''' creating a brand-new block when no Data entry exists for the target — in that path the
    ''' synthetic name (<c>targetShape.Target.Replace(":","_") &amp; slider.Nombre</c>) is safe
    ''' because there is no prior block to conflict with.
    '''
    ''' ⛔ Looking up by that synthetic name FIRST is wrong when the actual on-disk block name
    ''' differs from it (external .osd with another naming convention, or a shape renamed after
    ''' the .osd was authored): the lookup misses the just-materialized block, creates a NEW EMPTY
    ''' one, and donor diffs land there while the real block with the target's pre-existing diffs
    ''' sits orphaned.
    ''' </summary>
    Public Shared Function GetEditableTargetBlock(targetShape As Shape_class,
                                                slider As Slider_class,
                                                sliderSet As SliderSet_Class,
                                                osdFilename As String) As OSD_Block_Class
        Dim targetDatas = slider.Datas.Where(Function(d) d.RelatedShape Is targetShape).ToList()
        If targetDatas.Any(Function(d) d.Islocal) Then
            targetDatas = targetDatas.Where(Function(d) d.Islocal).ToList()
        End If

        ' Materialize externals to local and capture the resulting blocks in order.  The
        ' first materialized block is the one that holds the target's pre-existing diffs;
        ' donor diffs append onto it so the merged shape carries both.
        Dim materializedBlocks As New List(Of OSD_Block_Class)()
        For Each dat In targetDatas
            materializedBlocks.AddRange(dat.MaterializeEditableLocalBlocks())
        Next

        If materializedBlocks.Count > 0 Then Return materializedBlocks(0)

        ' No Data entry for this target — create one with the canonical synthetic name.
        ' Safe to use the synthetic name here because there is no prior block to mismatch.
        Dim blockName = targetShape.Target.Replace(":", "_") & slider.Nombre
        Dim targetBlock = sliderSet.OSDContent_Local.Blocks.FirstOrDefault(
            Function(b) b.BlockName.Equals(blockName, StringComparison.OrdinalIgnoreCase))

        If targetBlock IsNot Nothing Then Return targetBlock
        targetBlock = New OSD_Block_Class(sliderSet.OSDContent_Local) With {.BlockName = blockName}
        sliderSet.OSDContent_Local.Blocks.Add(targetBlock)

        slider.Datas.Add(New Slider_Data_class(blockName, slider, targetShape.Target, osdFilename))

        Return targetBlock
    End Function
End Class

