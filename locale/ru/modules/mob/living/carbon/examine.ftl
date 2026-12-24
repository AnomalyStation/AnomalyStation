# BandaStation: code/modules/mob/living/carbon/examine.dm
youre-struggling-to-make-out-any-details = Вам сложно разглядеть какие-либо детали...
# machine draft
it-appears-that-brain-is-missing = Кажется, { WORD($a1) } мозг отсутствует...
# machine draft
text = { $a1 }
# machine draft
text-3 = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } инородный предмет: { $a3 } { $a4 } (место: { CASE($a7, "nom") })!
# machine draft
text-4 = <a href='byond://?src={ $a1 };remove_tourniquet={ $a2 }'>{ $a3 }</a>
# machine draft
tightly-secured-around = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } туго затянуто: { $a3 } { $a4 } (место: { $a6 ->
        [neck] шея
       *[other] { CASE($a6, "nom") }
    }).
# machine draft
text-5 = <a href='byond://?src={ $a1 };gauze_limb={ $a2 }'>{ $a3 }</a>
# machine draft
there-is-some-wrapped-around = Вокруг { CASE($a3, "gen") } { CASE($a4, "gen") } обмотано: { $a1 } { $a2 }.
# machine draft
looks = { CAPITALIZE(CASE($a2, "nom")) } { $a3 ->
        [mangled] выглядит сплошным месивом
        [smoldering] дымится
       *[other] выглядит очень плохо
    }!
# machine draft
is-missing = <B>{ CAPITALIZE(CASE($a2, "nom")) } отсутствует!</B>
# machine draft
is-missing-2 = { CAPITALIZE(CASE($a2, "nom")) } отсутствует!
# machine draft
look-all-right-now = { CAPITALIZE(WORD($a1)) } теперь выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } нормально...
# machine draft
really-keep-to-the-left = { CAPITALIZE(WORD($a1)) } всё время держ{ GENDER($a1) ->
        [plural] атся
       *[other] ится
    } левее...
# machine draft
nt-seem-all-there = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } каким-то неполным...
# machine draft
minor = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } незначительные { $a3 ->
        [bruising] ушибы
        [burns] ожоги
        [denting] вмятины
        [charring] подпалины
       *[other] { $a3 }
    }.
# machine draft
moderate = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } <b>умеренные</b> { $a3 ->
        [bruising] ушибы
        [burns] ожоги
        [denting] вмятины
        [charring] подпалины
       *[other] { $a3 }
    }!
# machine draft
severe = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } серьёзные { $a3 ->
        [bruising] ушибы
        [burns] ожоги
        [denting] вмятины
        [charring] подпалины
       *[other] { $a3 }
    }!
# machine draft
restrained-by-s-grip = { CAPITALIZE(WORD($a1)) } скован{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    } хваткой { CASE($a3, "gen") }.
# machine draft
severely-malnourished = { CAPITALIZE(WORD($a1)) } сильно истощ{ GENDER($a1) ->
        [female] ена
        [neuter] ено
        [plural] ены
       *[other] ён
    }.
# machine draft
plump-and-delicious-looking-like-a-fat = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } пухло и аппетитно - как маленький толстый поросенок. Вкусный поросенок.
# machine draft
quite-chubby = <b>{ CAPITALIZE(WORD($a1)) } довольно пухл{ GENDER($a1) ->
        [female] ая
        [neuter] ое
        [plural] ые
       *[other] ый
    }.</b>
# machine draft
look-a-bit-grossed-out = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } немного брезгливо.
# machine draft
look-really-grossed-out = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } очень брезгливо.
# machine draft
look-extremely-disgusted = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } так, будто испытыва{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } крайнее отвращение.
# machine draft
pale-skin = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } бледная кожа.
# machine draft
look-like-pale-death = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } бледнее самой смерти.
# machine draft
resemble-a-crushed-empty-juice-pouch = <b>{ CAPITALIZE(WORD($a1)) } напомина{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } раздавленный пустой пакетик из-под сока.</b>
# machine draft
blood-is-visible-in-open = Видна кровь в открытых ранах { CASE($a2, "gen") }, но она скопилась и не течёт.
# machine draft
bleeding-from = { CAPITALIZE(WORD($a1)) } истека{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } кровью{ $a5 } из { CASE($a4, "gen") }!
# BandaStation: code/modules/mob/living/carbon/examine.dm
incredibly-quickly = {" "}невероятно быстро
# machine draft
holding-to-slow-the-bleeding = { CAPITALIZE(WORD($a1)) } зажима{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } { CASE($a4, "acc") }, чтобы замедлить кровотечение!
# machine draft
emitting-a-gentle-blue-glow = { CAPITALIZE(WORD($a1)) } излуча{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } слабое голубое свечение!
# machine draft
nt-responding-to-anything-around-and-see = { CAPITALIZE(WORD($a1)) } ни на что вокруг не реагиру{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } и, похоже, сп{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    }.
# machine draft
a-holy-aura-about = От { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } исходит святая аура.
# machine draft
barely-conscious = { CAPITALIZE(WORD($a1)) } едва в сознании.
# machine draft
a-stupid-expression-on-face = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } глупое выражение лица.
# BandaStation: code/modules/mob/living/carbon/examine.dm
soul-is-pending = Душа всё ещё тут...
# machine draft
totally-catatonic-the-stresses-of-life-i = { CAPITALIZE(WORD($a1)) } в полной кататонии. Тяготы жизни в глубоком космосе, видимо, оказались { GENDER($a1) ->
        [female] ей
        [plural] им
       *[other] ему
    } не по силам. Восстановление маловероятно.
# machine draft
a-blank-absent-minded-stare-and-appears = { CAPITALIZE(WORD($a1)) } смотр{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } пустым отсутствующим взглядом и, похоже, совершенно ни на что не реагиру{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    }. Возможно, { GENDER($a1) ->
        [female] она может
        [neuter] оно может
        [plural] они могут
       *[other] он может
    } скоро прийти в себя.
# machine draft
visible-scarring-you-can-look-again-to = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } заметные шрамы, можно посмотреть ещё раз, чтобы разглядеть их получше...
# machine draft
several-bad-scars-you-can-look-again = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } несколько тяжёлых шрамов, можно посмотреть ещё раз, чтобы разглядеть их получше...
# machine draft
significantly-disfiguring-scarring-you-c = <i>У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } сильно обезображивающие шрамы, можно посмотреть ещё раз, чтобы разглядеть их получше...</i>
# machine draft
just-absolutely-fucked-up-you-can-look = <b><i>{ CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } абсолютно ужасно; можно посмотреть ещё раз, чтобы разглядеть шрамы...</i></b>
# machine draft
skin-has-rotted-into-a-sickly-green = { CAPITALIZE(WORD($a1)) } кожа сгнила и приобрела болезненно-зелёный цвет.
# BandaStation: code/modules/mob/living/carbon/examine.dm
this-body-has-been-reduced-to-a = Это тело превратилось в гротескную шелуху.
# machine draft
a-skilled-hand-has-mapped-this-ones = Умелая рука изучила все внутренние хитросплетения этого тела. Будущие эксперименты над ним пройдут гораздо легче. <b><i>Изысканно.</i></b>
# BandaStation: code/modules/mob/living/carbon/examine.dm
quirks = <b>Черты:</b> { $a1 }
# machine draft
limp-and-unresponsive-there-are-no-signs = { CAPITALIZE(WORD($a1)) } обмяк{ GENDER($a1) ->
        [female] ла
        [neuter] ло
        [plural] ли
       *[other] {""}
    } и не реагиру{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    }; признаков жизни нет, но другая душа ещё может занять { WORD($a3) } место...
# machine draft
limp-and-unresponsive-there-are-no-signs-2 = { CAPITALIZE(WORD($a1)) } обмяк{ GENDER($a1) ->
        [female] ла
        [neuter] ло
        [plural] ли
       *[other] {""}
    } и не реагиру{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    }; нет признаков жизни...
# machine draft
limp-and-unresponsive-there-are-no-signs-3 = { CAPITALIZE(WORD($a1)) } обмяк{ GENDER($a1) ->
        [female] ла
        [neuter] ло
        [plural] ли
       *[other] {""}
    } и не реагиру{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    }; нет признаков жизни, и { WORD($a3) } душа ушла...
# machine draft
holding-in = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } в { CASE($a5, "pre") }: { $a3 }.
# machine draft
a-in-place-of = Вместо { CASE($a5, "gen") } у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
text-6 = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } { $a3 } руки скованы { $a4 ->
        [handcuffed] наручниками
       *[other] кабелем
    }!
# machine draft
eyes-are-glowing-with-an-unnatural-red = <B>{ CAPITALIZE(WORD($a1)) } глаза светятся неестественной красной аурой!</B>
# machine draft
eyes-are-bloodshot = <B>{ CAPITALIZE(WORD($a1)) } глаза налиты кровью!</B>
# BandaStation: code/modules/mob/living/carbon/examine.dm
with-attached = {" "}с прикрепленными: { $a1 }
# machine draft
wearing = На { GENDER($a1) ->
        [female] ней
        [plural] них
       *[other] нём
    }: { $a3 }{ $a4 }.
# machine draft
wearing-on-head = На голове у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
on-face = На лице у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
wearing-around-neck = На шее у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
covering-eyes = Глаза у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } закрывает: { $a3 }.
# machine draft
on-ears = На ушах у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
wearing-2 = На { GENDER($a1) ->
        [female] ней
        [plural] них
       *[other] нём
    }: { $a3 }.
# machine draft
carrying-on = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } на { CASE($a5, "pre") } закреплено: { $a3 }.
# machine draft
on-back = За спиной у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
in-place-of = Вместо { CASE($a5, "gen") } у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
on-hands = На руках у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
stained-hand = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } { $a5 ->
        [s] руки
       *[other] рука
    } { $a4 ->
        [blood] в крови
       *[other] в пятнах ({ $a4 })
    }!
# machine draft
blood-stained-hand = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } { $a4 ->
        [s] окровавленные руки
       *[other] окровавленная рука
    }!
# machine draft
about-waist = На поясе у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# machine draft
wearing-on-feet = На ногах у { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    }: { $a3 }.
# BandaStation: code/modules/mob/living/carbon/examine.dm
rank = Должность: { $a1 }
# BandaStation: code/modules/mob/living/carbon/examine.dm
front-photo-side-photo = <a href='byond://?src={ $a1 };hud=1;photo_front=1;examine_time={ $a2 }'>[Фото спереди]</a><a href='byond://?src={ $a3 };hud=1;photo_side=1;examine_time={ $a4 }'>[Фото сбоку]</a>
# BandaStation: code/modules/mob/living/carbon/examine.dm
medical-security-analysis = Медицинский и безопасности анализы
# BandaStation: code/modules/mob/living/carbon/examine.dm
medical-analysis = Медицинский анализ
# BandaStation: code/modules/mob/living/carbon/examine.dm
security-analysis = Анализ безопасности
# BandaStation: code/modules/mob/living/carbon/examine.dm
detected-cybernetic-modifications = <span class='notice ml-1'>Обнаружены кибернетические модификации:</span>
# machine draft
text-8 = <span class='notice ml-2'>{ $a1 }</span>
# BandaStation: code/modules/mob/living/carbon/examine.dm
record-missing = [Запись отсутствует]
# BandaStation: code/modules/mob/living/carbon/examine.dm
medical-evaluation = <a href='byond://?src={ $a1 };hud=m;evaluation=1;examine_time={ $a2 }'>[Медицинское обследование]</a>
# BandaStation: code/modules/mob/living/carbon/examine.dm
see-quirks = <a href='byond://?src={ $a1 };hud=m;quirk=1;examine_time={ $a2 }'>[Показать черты]</a>
# BandaStation: code/modules/mob/living/carbon/examine.dm
none = Пусто.
# BandaStation: code/modules/mob/living/carbon/examine.dm
criminal-status = Криминальный статус: <a href='byond://?src={ $a1 };hud=s;status=1;examine_time={ $a2 }'>[{ $a3 }]</a>
# BandaStation: code/modules/mob/living/carbon/examine.dm
criminal-status-2 = Криминальный статус: { $a1 }
# BandaStation: code/modules/mob/living/carbon/examine.dm
important-notes = Важные заметки: { $a1 }
# BandaStation: code/modules/mob/living/carbon/examine.dm
security-record-view = Записи охраны: <a href='byond://?src={ $a1 };hud=s;view=1;examine_time={ $a2 }'>[Показать]</a>
# machine draft
add-citation-add-crime-add-note = <a href='byond://?src={ $a1 };hud=s;add_citation=1;examine_time={ $a2 }'>[Добавить штраф]</a><a href='byond://?src={ $a3 };hud=s;add_crime=1;examine_time={ $a4 }'>[Добавить преступление]</a><a href='byond://?src={ $a5 };hud=s;add_note=1;examine_time={ $a6 }'>[Добавить заметку]</a>
# machine draft
s-medical-sensors-are-sparking = Медицинские датчики { CASE($a1, "gen") } искрят.
# machine draft
text-11 = У { GENDER($a1) ->
        [female] неё
        [plural] них
       *[other] него
    } есть: { $a3 }.
# machine draft
appear-to-be = { CAPITALIZE(CASE($a1, "nom")) } выглядит так: { $a3 }
# machine draft
appear-to-have-committed-suicide-there-i = Похоже, это самоубийство... надежды на спасение нет.
# machine draft
text-2 = <a href='byond://?src={ $a1 };embedded_object={ $a2 };embedded_limb={ $a3 }'>{ $a4 }</a>
# machine draft
appear-to-have-been-dissected-useless-fo = Похоже, тело уже вскрывали. Для осмотра оно бесполезно... <b><i>пока что.</i></b>
# machine draft
text-9 = <a href='byond://?src={ $a1 };hud=m;physical_status=1;examine_time={ $a2 }'>[{ $a3 }]</a>
# machine draft
text-10 = <a href='byond://?src={ $a1 };hud=m;mental_status=1;examine_time={ $a2 }'>[{ $a3 }]</a>
# machine draft
text-7 = <a href='byond://?src={ WORD($a1) };see_id=1;id_ref={ WORD($a2) };id_name={ WORD($a3) };examine_time={ WORD($a4) }'>{ WORD($a5) }</a>
