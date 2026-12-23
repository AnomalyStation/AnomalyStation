# machine draft
has-no-mind-to-read = У { CASE($a1, "gen") } нет разума, который можно прочесть!
# machine draft
is-dead = { CAPITALIZE(CASE($a1, "nom")) } мёртв{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
is-robotic-you-cant-read-mind = { CAPITALIZE(CASE($a1, "nom")) } роботизирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, вы не можете прочитать мысли { CASE($a2, "gen") }!
# machine draft
as-you-reach-into-s-mind-you = Когда вы проникаете в разум { CASE($a1, "gen") }, вас останавливает ментальный блок. Похоже, ваши планы сорваны.
# machine draft
you-plunge-into-your-mind-yep-its = Вы погружаетесь в свой разум... Да, это ваш разум.
# machine draft
you-seek-the-truth-i-will-show = ТЫ ИЩЕШЬ ИСТИНУ? Я ПОКАЖУ ТЕБЕ ВСЁ.
# machine draft
as-you-reach-into-s-mind-you-2 = Когда вы проникаете в разум { CASE($a1, "gen") }, вы чувствуете подавляющую пустоту внутри. Поистине злое существо. { $a2 }
# machine draft
its-nice-to-find-someone-who-is = Приятно найти единомышленника.
# machine draft
what-is-wrong-with-this-person = Что не так с этим человеком?
# machine draft
you-plunge-into-s-mind-and-discover = <i>Вы погружаетесь в разум { CASE($a1, "gen") } и обнаруживаете...</i>
# machine draft
you-feel-something-foreign-enter-your-mi = Вы чувствуете, как что-то чужеродное проникает в ваш разум.
# machine draft
drifting-memories-of-past-conversations = ...Уплывающие воспоминания о прошлых разговорах:
# machine draft
intent-to = ...Намерение: <b>{ $a1 ->
         [harm] навредить
        *[help] помочь
    }</b>.
# machine draft
harm = вред
# BandaStation: modular_bandastation/translations/public/ru_emotes.toml
help = help
# machine draft
true-identity-of = ...Истинная личность <b>{ CASE($a1, "gen") }</b>.
# machine draft
you-attempt-to-analyze-s-current-thought = Вы пытаетесь проанализировать текущие мысли { CASE($a1, "gen") }, но не можете проникнуть в { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } разум - похоже, вам помешали.
# machine draft
you-analyze-s-current-thoughts = <i>Вы анализируете текущие мысли { CASE($a1, "gen") }...</i><br>&emsp;"{ $a2 }"...
# machine draft
internal-antenna = внутренняя антенна
    .gen = внутренней антенны
    .dat = внутренней антенне
    .acc = внутреннюю антенну
    .ins = внутренней антенной
    .pre = внутренней антенне
    .gender = female
