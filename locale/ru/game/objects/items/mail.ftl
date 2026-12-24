# machine draft
nothing-to-disable = нечего отключать!
# machine draft
hold-it = держи!
# machine draft
you-cant-open-somebody-elses-mail-thats = Вы не можете вскрывать чужую почту! Это <em>незаконно</em>!
# machine draft
unwrapping = разворачивание...
# machine draft
this-mail-has-no-postmarking-of-any = На этом письме нет никаких почтовых штемпелей...
# machine draft
you-notice-the-postmarking-on-the-front = <i>Вы замечаете почтовый штемпель на лицевой стороне письма...</i>
# machine draft
mail-for = { $a1 ->
        [Uncertfieid] Незаверенная
       *[other] Заверенная NT
    } почта для { CASE($a2, "gen") }.
# machine draft
certified-mail-for = Заказное письмо для { CASE($a1, "gen") }.
# machine draft
this-is-a-dead-letter-mail-with = Это недоставленное письмо без получателя.
# machine draft
disarming-trap = обезвреживание ловушки...
# machine draft
disarmed = обезврежено
# machine draft
tinkering-with-something = что-то мастерю...
# machine draft
disarmed-something = что-то обезоружено...?
# machine draft
guerilla-letter-assembler = Сборщик партизанских писем
# machine draft
gla-postal-service-right-on-schedule = Почтовая служба GLA, точно по расписанию.
# machine draft
make-it-look-like-an-envelope-or = Сделать это похожим на конверт или на обычную почту?
# machine draft
mail-counterfeiting = Подделка почты
# machine draft
arm-it = Взвести?
# machine draft
choose-a-recipient = Выберите получателя
# machine draft
enter-mail-title-or-leave-it-blank = Введите заголовок письма или оставьте пустым
# machine draft
distribute-by-hand-or-via-destination-ta = Доставляйте вручную или через маркировщик назначения, используя сертифицированную NT систему мусоропровода.
# machine draft
you-notice-the-manufacturer-information = <i>Вы замечаете на боку устройства информацию о производителе...</i>
# machine draft
for = { $a1 }: { $a2 } ({ WORD($a3) })
    .gen = { CASE($a1, "gen") }: { $a2 } ({ WORD($a3) })
    .dat = { CASE($a1, "dat") }: { $a2 } ({ WORD($a3) })
    .acc = { CASE($a1, "acc") }: { $a2 } ({ WORD($a3) })
    .ins = { CASE($a1, "ins") }: { $a2 } ({ WORD($a3) })
    .pre = { CASE($a1, "pre") }: { $a2 } ({ WORD($a3) })
    .gender = { GENDER($a1) }
# machine draft
for-adventurers = { CASE($a1, "nom") } для искателей приключений
    .gen = { CASE($a1, "gen") } для искателей приключений
    .dat = { CASE($a1, "dat") } для искателей приключений
    .acc = { CASE($a1, "acc") } для искателей приключений
    .ins = { CASE($a1, "ins") } для искателей приключений
    .pre = { CASE($a1, "pre") } для искателей приключений
    .gender = { GENDER($a1) }
# machine draft
for-the-truth-about-the-arcade-centcom = { CASE($a1, "nom") } с правдой об игровом автомате, которую Центком не желает слышать
    .gen = { CASE($a1, "gen") } с правдой об игровом автомате, которую Центком не желает слышать
    .dat = { CASE($a1, "dat") } с правдой об игровом автомате, которую Центком не желает слышать
    .acc = { CASE($a1, "acc") } с правдой об игровом автомате, которую Центком не желает слышать
    .ins = { CASE($a1, "ins") } с правдой об игровом автомате, которую Центком не желает слышать
    .pre = { CASE($a1, "pre") } с правдой об игровом автомате, которую Центком не желает слышать
    .gender = { GENDER($a1) }
# machine draft
for-those-feeling-working-at-nanotrasen = { CASE($a1, "nom") } для тех, у кого особые чувства к работе в Нанотрейзен
    .gen = { CASE($a1, "gen") } для тех, у кого особые чувства к работе в Нанотрейзен
    .dat = { CASE($a1, "dat") } для тех, у кого особые чувства к работе в Нанотрейзен
    .acc = { CASE($a1, "acc") } для тех, у кого особые чувства к работе в Нанотрейзен
    .ins = { CASE($a1, "ins") } для тех, у кого особые чувства к работе в Нанотрейзен
    .pre = { CASE($a1, "pre") } для тех, у кого особые чувства к работе в Нанотрейзен
    .gender = { GENDER($a1) }
# machine draft
with-incredibly-important-artifact-deliv = { CASE($a1, "nom") } с НЕВЕРОЯТНО ВАЖНЫМ АРТЕФАКТОМ - ДОСТАВИТЬ В НАУЧНЫЙ ОТДЕЛ. ОБРАЩАТЬСЯ ОСТОРОЖНО.
    .gen = { CASE($a1, "gen") } с НЕВЕРОЯТНО ВАЖНЫМ АРТЕФАКТОМ - ДОСТАВИТЬ В НАУЧНЫЙ ОТДЕЛ. ОБРАЩАТЬСЯ ОСТОРОЖНО.
    .dat = { CASE($a1, "dat") } с НЕВЕРОЯТНО ВАЖНЫМ АРТЕФАКТОМ - ДОСТАВИТЬ В НАУЧНЫЙ ОТДЕЛ. ОБРАЩАТЬСЯ ОСТОРОЖНО.
    .acc = { CASE($a1, "acc") } с НЕВЕРОЯТНО ВАЖНЫМ АРТЕФАКТОМ - ДОСТАВИТЬ В НАУЧНЫЙ ОТДЕЛ. ОБРАЩАТЬСЯ ОСТОРОЖНО.
    .ins = { CASE($a1, "ins") } с НЕВЕРОЯТНО ВАЖНЫМ АРТЕФАКТОМ - ДОСТАВИТЬ В НАУЧНЫЙ ОТДЕЛ. ОБРАЩАТЬСЯ ОСТОРОЖНО.
    .pre = { CASE($a1, "pre") } с НЕВЕРОЯТНО ВАЖНЫМ АРТЕФАКТОМ - ДОСТАВИТЬ В НАУЧНЫЙ ОТДЕЛ. ОБРАЩАТЬСЯ ОСТОРОЖНО.
    .gender = { GENDER($a1) }
# machine draft
important = { GENDER($a1) ->
        [female] важная
        [neuter] важное
        [plural] важные
       *[other] важный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] важной
        [plural] важных
       *[other] важного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] важной
        [plural] важным
       *[other] важному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] важную
        [neuter] важное
        [plural] важные
       *[other] важный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] важной
        [plural] важными
       *[other] важным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] важной
        [plural] важных
       *[other] важном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
