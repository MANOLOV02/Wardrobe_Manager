' Version Uploaded of Wardrobe 3.2.0

''' <summary>Lo que se elige en la ventana de capas y vale para la proxima vez que se abre (<see cref="WM_Config.Layering"/>). El orden de las prendas y el papel de cada una no
''' estan aca: son de cada proyecto y se recuerdan mientras esta abierto (<see cref="SliderSet_Class.LayeringPapeles"/>).</summary>
Public NotInheritable Class LayeringOptions

    ''' <summary>A donde va lo tapado del todo.</summary>
    Public Enum LoTapado
        SliderZap
        ''' <summary>La mascara de vertices del editor, para seguir a mano.</summary>
        Mascara
        Dejar
    End Enum

    Public Property Tapado As LoTapado = LoTapado.SliderZap
    ''' <summary>Lo que asoma a traves de una prenda de encima pasa por debajo de ella. Sin esto queda donde estaba, y a la vista.</summary>
    Public Property Meter As Boolean = True
    ''' <summary>Lo que se metio se mueve con la prenda que lo cubre.</summary>
    Public Property CopiarPesos As Boolean = True
    ''' <summary>Se calcula en la pose elegida para mirar, y no en reposo: lo que se saca y lo que se mueve valen para esa.</summary>
    Public Property EnLaPose As Boolean
    Public Property Ajustes As New LayeringEngine.Ajustes

    ''' <summary>Las leidas de un archivo, con lo de fabrica donde no trae nada (un "null").</summary>
    Friend Shared Function Completas(leidas As LayeringOptions) As LayeringOptions
        If leidas Is Nothing Then Return New LayeringOptions
        If leidas.Ajustes Is Nothing Then leidas.Ajustes = New LayeringEngine.Ajustes
        Return leidas
    End Function

End Class
