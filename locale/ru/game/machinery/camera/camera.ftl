# BandaStation: code/game/machinery/camera/camera.dm
it-has-electromagnetic-interference-shie = Она защищена от электромагнитных помех.
# BandaStation: code/game/machinery/camera/camera.dm
it-can-be-shielded-against-electromagnet = Она может быть защищена от электромагнитных помех с помощью <b>плазмы</b>.
# BandaStation: code/game/machinery/camera/camera.dm
it-has-an-x-ray-photodiode-installed = Она оборудована рентгеновским фотодиодом.
# BandaStation: code/game/machinery/camera/camera.dm
it-can-be-upgraded-with-an-x = Она может быть оборудована рентгеновским фотодиодом с помощью <b>газового анализатора</b>.
# BandaStation: code/game/machinery/camera/camera.dm
it-has-a-proximity-sensor-installed = Она оборудована датчиком движения.
# BandaStation: code/game/machinery/camera/camera.dm
it-can-be-upgraded-with-a-proximity = Она может быть улучшена с помощью <b>датчика движения</b>.
# BandaStation: code/game/machinery/camera/camera.dm
its-currently-deactivated = Она сейчас выключена.
# BandaStation: code/game/machinery/camera/camera.dm
youll-need-to-open-its-maintenance-panel = Вам придётся открыть панель техобслуживания с помощью <b>отвёртки</b>, чтобы включить её.
# BandaStation: code/game/machinery/camera/camera.dm
its-maintenance-panel-is-currently-open = Панель техобслуживания открыта.
# BandaStation: code/game/machinery/camera/camera.dm
it-can-reactivated-with-wirecutters = Она может быть перезапущена с помощью <b>кусачек</b>.
# machine draft
text-2 = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [deactivates] отключается
       *[reactivates] снова включается
    }!
# BandaStation: code/game/machinery/camera/camera.dm
the-screen-bursts-into-static = Статика покрывает экран!
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [deactivates] отключает
       *[reactivates] снова включает
    } { CASE($a3, "acc") }!
