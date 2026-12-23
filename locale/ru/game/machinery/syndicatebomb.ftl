# machine draft
the-patented-external-shell-design-is-re = Запатентованная конструкция внешней оболочки устойчива к «вероятно, всем» формам внешнего взрывного сжатия и защищает электронно-инициируемое ядро бомбы от случайной преждевременной детонации.
# machine draft
a-small-window-reveals-some-information = Небольшое окошко показывает информацию о начинке: { $a1 }.
# machine draft
a-digital-display-on-it-reads = Цифровой дисплей на нём показывает «{ $a1 }».
# machine draft
the-digital-display-on-it-is-inactive = Цифровой дисплей на нём неактивен.
# machine draft
the-bomb-must-be-placed-on-solid = Бомбу нужно поставить на твёрдую землю, чтобы прикрепить её.
# machine draft
you-firmly-wrench-the-bomb-to-the = Вы крепко прикручиваете бомбу гаечным ключом к полу.
# machine draft
the-bolts-lock-in-place = Болты фиксируются на месте.
# machine draft
you-wrench-the-bomb-from-the-floor = Вы отсоединяете бомбу от пола гаечным ключом.
# machine draft
the-bolts-are-locked-down = Болты заблокированы!
# machine draft
you-the-wire-panel = Вы { $a1 ->
         [open] открываете
        *[close] закрываете
    } панель проводов.
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# machine draft
you-carefully-pry-out = Вы осторожно выковыриваете { CASE($a1, "acc") }.
# machine draft
there-isnt-anything-in-here-to-remove = Здесь нечего убирать!
# machine draft
the-wires-connecting-the-shell-to-the = Провода, соединяющие оболочку со взрывчаткой, удерживают её!
# machine draft
the-cover-is-screwed-on-it-wont = Крышка привинчена, её не поддеть!
# machine draft
you-start-to-cut-apart = Вы начинаете разрезать { CASE($a1, "acc") }...
# machine draft
you-cut-apart = Вы разрезаете { CASE($a1, "acc") } на части.
# machine draft
is-already-loaded-into-youll-have-to = { CAPITALIZE(CASE($a1, "nom")) } уже заряжен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в { CASE($a2, "acc") }! Сначала его нужно извлечь.
# machine draft
you-place-into = Вы помещаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
that-seems-like-a-really-bad-idea = Это кажется очень плохой идеей...
# machine draft
the-bomb-is-bolted-to-the-floor = Бомба прикручена к полу!
# machine draft
set-the-timer = Задать таймер{ $a1 }
# machine draft
the-longer-the-timer-the-harder-to = {" "}(чем дольше таймер, тем сложнее обезвредить!)
# machine draft
countdown = Обратный отсчёт
# machine draft
timer-set-for-seconds = таймер установлен на { $a1 } с.
# machine draft
would-you-like-to-start-the-countdown = Хотите начать обратный отсчёт сейчас?
# machine draft
bomb-timer = Таймер бомбы
# machine draft
the-bomb-is-already-active = Бомба уже активна!
# machine draft
seconds-until-detonation-please-clear-th = { CAPITALIZE($a1) } { $a1 ->
        [one] секунда
       *[few] секунды
        [many] секунд
    } до детонации, пожалуйста, покиньте зону.
# machine draft
has-been-activated-at = { CAPITALIZE(CASE($a1, "nom")) } активирован в { CASE($a2, "pre") }!
# machine draft
bomb-planted = Бомба заложена
# machine draft
that-had-primed-detonated = { CAPITALIZE(CASE($a1, "nom")) }, приведённый в готовность { CASE($a2, "ins") }, детонирует!
# machine draft
alert-bomb-has-been-defused-your-score = Внимание: бомба обезврежена. Ваш счёт теперь { $a1 } за { $a2 }! Сброс проводов через 5 секунд...
# machine draft
wont-fit-can-only-hold-up-to = { CAPITALIZE(CASE($a1, "nom")) } не помещается! { CAPITALIZE(CASE($a2, "nom")) } вмещает не более { $a3 } контейнеров.
# machine draft
you-load-with = Вы заряжаете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
use-in-hand-to-change-the-linked = Используйте в руке, чтобы изменить связанное измерение. Текущее измерение: { $a1 }.
# machine draft
none-output-will-be-random = Нет, результат будет случайным
# machine draft
set-to = установлено на { CASE($a1, "acc") }
# machine draft
found-triggered = Найдено: { $a1 }, сработало: { $a2 }.
# machine draft
alert-bomb-has-detonated-your-score-is = Внимание: бомба взорвалась. Ваш счёт теперь { $a1 } из { $a2 }. Сброс проводов...
# machine draft
syndicate-bomb = Бомба Синдиката
    .gen = Бомбы Синдиката
    .dat = Бомбе Синдиката
    .acc = Бомбу Синдиката
    .ins = Бомбой Синдиката
    .pre = Бомбе Синдиката
    .gender = female
# machine draft
a-large-and-menacing-device-can-be = Большое и грозное устройство. Можно прикрутить к полу гаечным ключом.
# machine draft
multi-dimensional-payload = многомерный заряд
    .gen = многомерного заряда
    .dat = многомерному заряду
    .acc = многомерный заряд
    .ins = многомерным зарядом
    .pre = многомерном заряде
    .gender = male
# machine draft
a-wicked-payload-meant-to-wildly-transmu = Зловещий заряд, созданный для буйной трансмутации местности на большой площади, - сила, которой не должен владеть простой смертный.
