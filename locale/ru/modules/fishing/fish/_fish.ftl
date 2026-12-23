# machine draft
slaps-self-with-but-nothing-happens = { CAPITALIZE(CASE($a1, "nom")) } бьёт себя { CASE($a3, "ins") }, но ничего не происходит!
# machine draft
slaps-self-with-but-fails-to-go = { CAPITALIZE(CASE($a1, "nom")) } бьёт себя { CASE($a3, "ins") }, но не решается довести дело до конца!
# machine draft
checking-pulse = проверка пульса
# machine draft
checks-the-pulse-of-with = { CAPITALIZE(CASE($a1, "nom")) } проверяет пульс { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }.
# machine draft
you-check-the-pulse-of-with = Вы проверяете пульс { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }.
# machine draft
appears-to-be-perfectly-healthy = { CAPITALIZE(CASE($a1, "nom")) } совершенно здоров{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
stuck-to-your-hand = { CAPITALIZE(CASE($a1, "nom")) } прилип{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к вашей руке!
# machine draft
releasing-fish = выпуск рыбы...
# machine draft
fish-released = рыба выпущена
# machine draft
bye-bye = Пока, { $a1 }.
# machine draft
may-rest-in-peace = Да { GENDER($a1) ->
        [plural] покоятся
       *[other] покоится
    } { WORD($a1) } с миром...
# machine draft
releases-into = { CAPITALIZE(CASE($a1, "nom")) } выпускает { CASE($a2, "acc") } в { CASE($a3, "acc") }
# machine draft
you-release-into = Вы выпускаете { CASE($a1, "acc") } в { CASE($a2, "acc") }. { $a3 }
# machine draft
you-hear-a-splash = Вы слышите всплеск.
# machine draft
slips-out-of-your-hands-in-pain = { CAPITALIZE(CASE($a1, "nom")) } выскальзывает из ваших рук от боли!
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
text = { $a1 } { $a2 }
# machine draft
isnt-hungry = не голоден
# BandaStation: code/modules/antagonists/voidwalker/voidwalker_mob.dm
is-dead = мёртв!
# machine draft
fed = накормлен { $a1 }
# machine draft
caught-by-on = Поймано { $a1 } в { CASE($a2, "pre") }.
# machine draft
cm-long = Длина: { $a2 } см.
# machine draft
weigh = { WORD($a1) } { GENDER($a1) ->
        [plural] весят
       *[other] весит
    } { $a3 } { $a4 }.
# machine draft
the-standard-unit-of-measurement-for-spa = стандартная единица измерения для рыб космической эры
# machine draft
kiloclam = киломорская ракушка
# machine draft
been-edited-by-a-fish-genegun-ll = { WORD($a1) } отредактирован{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } рыбьим генным пистолетом. { WORD($a2) } { GENDER($a2) ->
        [plural] умрут
       *[other] умрёт
    } при повторном редактировании.
# machine draft
can-be-used-as-a-fishing-bait = Можно использовать как наживку для рыбалки.
# machine draft
been-bitten-by-someone = { CAPITALIZE(CASE($a1, "acc")) } кто-то укусил.
# machine draft
text-2 = { WORD($a1) } { $a2 }.
# machine draft
taking-the-big-snooze = глубокий сон
# BandaStation: modular_bandastation/translations/public/ru_emotes.toml
dead = Э.: притвориться мертвым
# machine draft
starving = голодает
# machine draft
drowning = утопление
# machine draft
dying = умирающий
# machine draft
very-unhealthy = очень нездоров
# machine draft
unhealthy = нездоровый
# machine draft
mostly-healthy = в основном здоров
# machine draft
disperses-into = { CAPITALIZE(CASE($a1, "nom")) } рассеивается в { CASE($a2, "pre") }
# machine draft
twitches-for-a-moment = на мгновение дёргается!
# BandaStation: code/modules/mob/living/basic/vermin/mouse.dm
invalid-creature = недопустимое существо!
# machine draft
not-dead = { CAPITALIZE(CASE($a1, "nom")) } не мертв{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-try-to-pet-but-motionless = Вы пытаетесь погладить { CASE($a1, "acc") }, но { WORD($a2) } не { GENDER($a2) ->
        [plural] шевелятся
       *[other] шевелится
    }!
# machine draft
you-try-to-pet-but-not-feeling = Вы пытаетесь погладить { CASE($a1, "acc") }, но { CASE($a2, "dat") } нездоровится!
# machine draft
runs-away-from-your-finger-as-you = { CAPITALIZE(CASE($a1, "nom")) } убегает от вашего пальца, когда вы опускаете его в воду!
# machine draft
you-try-to-pet-but-squirm-away = Вы пытаетесь погладить { CASE($a1, "acc") }, но { WORD($a2) } { GENDER($a2) ->
        [plural] вырываются
       *[other] вырывается
    }!
# machine draft
dances-around-before-biting = { CAPITALIZE(CASE($a1, "nom")) } пританцовывает перед тем, как укусить { CASE($a2, "acc") }!
# machine draft
dances-around-before-biting-you = { CAPITALIZE(CASE($a1, "nom")) } пританцовывает, а затем кусает вас!
# machine draft
bites-s-hand = { CAPITALIZE(CASE($a1, "nom")) } кусает руку { CASE($a2, "gen") }!
# machine draft
you-pet-as-you-hold-only-for = Вы гладите { CASE($a1, "acc") }, держа { CASE($a2, "acc") } в руке, а { WORD($a2) } радостно { GENDER($a2) ->
        [plural] кусают
       *[other] кусает
    } в ответ!
# machine draft
dances-around = { CAPITALIZE(CASE($a1, "nom")) } пляшет вокруг!
# machine draft
you-pet-as-you-hold = Вы гладите { CASE($a1, "acc") }, держа { CASE($a2, "acc") }.
# machine draft
starts-rapidly-slapping-self-with-it-loo = { CAPITALIZE(CASE($a1, "nom")) } начинает яростно шлёпать себя { CASE($a3, "ins") }! Похоже на попытку самоубийства!
# machine draft
check-pulse = Проверить пульс
# machine draft
cut = Разрезать
# machine draft
feed = Накормить
# machine draft
pet = Погладить
# machine draft
scan = Сканировать
# machine draft
release = Выпустить
