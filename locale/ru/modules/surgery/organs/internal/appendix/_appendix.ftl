# machine draft
inflamed = воспалённый{" "}
# machine draft
has-developed-spontaneous-appendicitis = У { CASE($a1, "gen") } внезапно развился аппендицит!
# machine draft
whoa-sick = Вот это да!
# machine draft
you-feel-a-stabbing-pain-in-your = Вы чувствуете колющую боль в животе!
# machine draft
your-feels-a-little-off = { $a1 ->
        [appendix] Ваш аппендикс ощущается как-то не так.
       *[other] Внизу живота что-то не так.
    }
# machine draft
appendix = аппендикс
# machine draft
lower-abdomen = нижняя часть живота
# machine draft
your-feels-sore = { $a1 ->
        [appendix] Ваш аппендикс ноет.
       *[other] Справа внизу живота ноет.
    }
# machine draft
lower-right-abdomen = правая нижняя часть живота
# machine draft
your-feels-like-its-on-fire = { $a1 ->
        [appendix] Ваш аппендикс как будто горит!
       *[other] Справа внизу живота как будто горит!
    }
# machine draft
inflamed-2 = <font color='#ff9933'>Воспалено</font>
# BandaStation: code/modules/surgery/organs/_organ.dm
remove-surgically = Удалить хирургическим путем.
# machine draft
pod-endoplasmic-reticulum = эндоплазматическая сеть капсулы
# machine draft
pod-golgi-apparatus = аппарат Гольджи стручка
# machine draft
pod-plastid = пластида стручка
# machine draft
pod-vesicle = пузырёк стручка
