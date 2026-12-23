# machine draft
alt-click-to-the-dust-cover = <b>alt + клик</b>, чтобы { $a1 ->
        [close] закрыть
       *[open] открыть
    } пылезащитную крышку.
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# machine draft
cover = крышка { $a1 ->
        [opened] открыта
       *[closed] закрыта
    }
# BandaStation: code/game/machinery/_machinery.dm
opened = открыта
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# machine draft
close-the-cover = закройте крышку!
# machine draft
open-the-cover = откройте крышку!
# machine draft
the-br-38-is-nanotrasens-latest-foray = BR-38 - последний шаг Нанотрейзен к полностью собственным, готовым к стандартной выдаче баллистическим винтовкам с ускорением.<br><br>Ускорительная рейка, встроенная в узел ствола, разгоняет выпущенные снаряды до более высоких скоростей, чем обычные пули, позволяя даже менее мощным патронам, таким как почтенный .38 Special, получить улучшенные баллистические характеристики и останавливающую силу. Хотя калибр делает это скорее карабином под пистолетный патрон, чем боевой винтовкой, бесчисленные споры в маркетинге и совете директоров о названии привели к тому, что пришлось чем-то пожертвовать; в данном случае - слегка вводящим в заблуждение обозначением.<br><br>Трудно скрыть всё о её проблемной разработке.<br><br>По горькой иронии для исторических проблем Нанотрейзен с баллистическим оружием безопасности, у BR-38 есть один существенный недостаток. Система вооружения может страдать от непреднамеренных сбоев из-за замкнутых систем распределения тепла, если вмешиваться в её устройство. Команды разработки оружия Нанотрейзен всё ещё работают над этим, а также пытаются выяснить, почему бортовые вычислительные системы оружия допускают столько ошибок расчёта, прежде чем перейти к полноценному коммерческому выпуску.
# machine draft
it-seems-like-you-could-use-an = Похоже, магазин можно извлечь <b>пустой рукой</b>.
# machine draft
can-fire-more-times-before-risking-syste = { CAPITALIZE(CASE($a1, "nom")) } может выстрелить ещё { $a2 } { $a2 ->
        [one] раз
        [few] раза
        [many] раз
       *[other] раза
    }, прежде чем появится риск деградации системы.
# machine draft
is-in-the-process-of-system-degradation = { CAPITALIZE(CASE($a1, "nom")) } в процессе деградации системы. Текущая стадия: { $a2 } из { $a3 }. Примените мультитул к { CASE($a4, "dat") } для перекалибровки. Либо вставьте в зарядник оружия.
# machine draft
you-can-to-learn-a-little-more = Можно <b>осмотреть поближе</b>, чтобы узнать немного больше о { CASE($a2, "pre") }.
# BandaStation: modular_bandastation/translations/public/ru_names/M-90gl_Carbine.toml
m-90gl-carbine = карабин M-90gl
    .gen = карабина M-90gl
    .dat = карабину M-90gl
    .acc = карабин M-90gl
    .ins = карабином M-90gl
    .pre = карабине M-90gl
    .gender = male
# machine draft
a-three-round-burst-223-toploading-carbi = Карабин калибра .223 с верхней подачей и стрельбой очередями по три патрона, обозначение «M-90gl». Снабжён подствольным гранатомётом.
# BandaStation: code/modules/projectiles/gun.dm
click = *щёлк*
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# machine draft
heat-distribution-systems-deactivated = система теплоотвода отключена
# machine draft
system-reset = система сброшена
# machine draft
gun-is-exploding-throw-it = оружие взрывается, бросайте!
# machine draft
reset-system = Перезагрузить систему
