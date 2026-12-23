# machine draft
alt-click-on-this-to-attempt-to = Alt-клик по этому, чтобы попытаться угнать шаттл. Потребуется несколько попыток (сейчас: этап { $a1 }/{ $a2 }).
# machine draft
it-will-take-you-seconds-to-reprogram = Перепрограммирование этапа навигационной прошивки шаттла займёт { $a1 } { $a1 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    }, а консоль будет автоматически блокироваться на { $a2 } { $a2 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    } после каждого этапа.
# machine draft
it-is-probably-best-to-fortify-your = Вероятно, лучше укрепить позицию, чтобы вас не прервали во время попытки, учитывая автоматические оповещения..
# machine draft
you-need-your-hands-free-before-you = Вам нужны свободные руки, чтобы управляться с { CASE($a1, "ins") }.
# machine draft
you-manage-to-open-a-user-mode = Вам удаётся открыть оболочку пользовательского режима на { CASE($a1, "pre") }, и сотни строк отладочного вывода проносятся перед глазами. Лучше оставить это в покое.
# machine draft
the-flight-plans-for-the-shuttle-havent = Полётные планы шаттла ещё не загружены, сейчас это не взломать.
# machine draft
the-emergency-shuttle-is-already-loaded = Эвакуационный шаттл уже загружен повреждённой навигационной нагрузкой. Что вам ещё от него нужно?
# machine draft
you-to-override-s-navigational-protocols = Вы { $a1 ->
        [begin] начинаете
       *[continue] продолжаете
    } взлом навигационных протоколов { CASE($a2, "gen") }.
# machine draft
begin = начать
# machine draft
continue = продолжить
# machine draft
appears-to-be-tampering-with = { CAPITALIZE(CASE($a1, "nom")) }, похоже, взламывает { CASE($a2, "acc") }.
# machine draft
you-hear-someone-tapping-computer-keys = Вы слышите, как кто-то стучит по клавишам.
# machine draft
you-reprogram-some-of-s-programming-putt = Вы перепрограммируете часть кода { CASE($a1, "gen") }, отправляя в тайм-аут на { $a2 } сек.
# machine draft
security-systems-present-on-console-any = На консоли есть системы безопасности. Любое несанкционированное вмешательство вызовет экстренное оповещение.
