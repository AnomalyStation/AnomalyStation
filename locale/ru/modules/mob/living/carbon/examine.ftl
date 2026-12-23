# BandaStation: code/modules/mob/living/carbon/examine.dm
youre-struggling-to-make-out-any-details = Вам сложно разглядеть какие-либо детали...
# BandaStation: code/modules/mob/living/carbon/examine.dm
it-appears-that-brain-is-missing = Кажется, { $a1 } мозг отсутствует...
# machine draft
text = { $a1 }
# machine draft
text-3 = { $a1 } { $a2 } { $a3 } { $a4 } { $a5 } { $a6 } { $a7 }!
# machine draft
text-4 = <a href='byond://?src={ $a1 };remove_tourniquet={ $a2 }'>{ $a3 }</a>
# machine draft
tightly-secured-around = { $a1 } { $a2 } { $a3 } { $a4 } плотно закреплено вокруг { CASE($a5, "gen") } { CASE($a6, "gen") }.
# machine draft
text-5 = <a href='byond://?src={ $a1 };gauze_limb={ $a2 }'>{ $a3 }</a>
# machine draft
there-is-some-wrapped-around = Вокруг { CASE($a3, "gen") } { CASE($a4, "gen") } обмотано: { $a1 } { $a2 }.
# machine draft
looks = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } выглядит { $a3 }!
# machine draft
is-missing = <B>{ CAPITALIZE(CASE($a1, "nom")) } { $a2 } отсутствует!</B>
# machine draft
is-missing-2 = { $a1 } { $a2 } отсутствует!
# machine draft
look-all-right-now = { CAPITALIZE(CASE($a1, "nom")) } выгляд{ $a2 } теперь нормально...
# machine draft
really-keep-to-the-left = { CAPITALIZE(CASE($a1, "nom")) } всё время держится левее...
# BandaStation: code/modules/mob/living/carbon/examine.dm
nt-seem-all-there = { $a1 } не выглядит полноценно...
# machine draft
minor = { $a1 } { $a2 } незначительный { $a3 }.
# machine draft
moderate = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } <b>умеренно</b> { $a3 }!
# machine draft
severe = { $a1 } { $a2 } сильный { $a3 }!
# machine draft
restrained-by-s-grip = { $a1 } { $a2 } скован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } хваткой { CASE($a3, "gen") }.
# machine draft
severely-malnourished = { $a1 } { $a2 } сильно истощённым.
# BandaStation: code/modules/mob/living/carbon/examine.dm
plump-and-delicious-looking-like-a-fat = { $a1 } выглядит пухло и аппетитно - как маленький толстый поросенок. Вкусный поросенок.
# BandaStation: code/modules/mob/living/carbon/examine.dm
quite-chubby = <b>{ $a1 } довольно пухлый.</b>
# BandaStation: code/modules/mob/living/carbon/examine.dm
look-a-bit-grossed-out = { $a1 } выглядит немного отвращенно.
# BandaStation: code/modules/mob/living/carbon/examine.dm
look-really-grossed-out = { $a1 } выглядит довольно отвращенно.
# BandaStation: code/modules/mob/living/carbon/examine.dm
look-extremely-disgusted = { $a1 } выглядит крайне отвращенно.
# machine draft
pale-skin = { $a1 } { $a2 } бледная кожа.
# BandaStation: code/modules/mob/living/carbon/examine.dm
look-like-pale-death = { $a1 } выглядит бледно, как сама смерть.
# BandaStation: code/modules/mob/living/carbon/examine.dm
resemble-a-crushed-empty-juice-pouch = <b>{ $a1 } напоминает раздавленный пустой пакетик из-под сока.</b>
# BandaStation: code/modules/mob/living/carbon/examine.dm
blood-is-visible-in-open = Видна кровь из { $a1 } открытых{" "}
# BandaStation: code/modules/mob/living/carbon/examine.dm
bleeding-from = { $a1 } кровоточит из{" "}
# BandaStation: code/modules/mob/living/carbon/examine.dm
but-it-has-pooled-and-is-not = , но кровь скопилась и не течет.
# BandaStation: code/modules/mob/living/carbon/examine.dm
incredibly-quickly = {" "}невероятно быстро
# BandaStation: code/modules/mob/living/carbon/examine.dm
holding-to-slow-the-bleeding = { $a1 } прижимает { $a4 }, чтобы замедлить кровотечение!
# BandaStation: code/modules/mob/living/carbon/examine.dm
emitting-a-gentle-blue-glow = { $a1 } излучает слабое голубое свечение!
# BandaStation: code/modules/mob/living/carbon/examine.dm
nt-responding-to-anything-around-and-see = { $a1 } не реагирует на { $a3 } окружение и, кажется, спит.
# machine draft
a-holy-aura-about = { $a1 } { $a2 } святую ауру вокруг { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/carbon/examine.dm
barely-conscious = { $a1 } едва находится в сознании.
# machine draft
a-stupid-expression-on-face = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } глупое выражение лица.
# BandaStation: code/modules/mob/living/carbon/examine.dm
soul-is-pending = Душа всё ещё тут...
# BandaStation: code/modules/mob/living/carbon/examine.dm
totally-catatonic-the-stresses-of-life-i = { $a1 } в полной кататонии. Стресс, связанный с жизнью в глубоком космосе, видимо, переселил { $a3 }. Восстановление маловероятно.
# machine draft
a-blank-absent-minded-stare-and-appears = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a2) ->
       *[male] смотрит
        [female] смотрит
        [neuter] смотрит
        [plural] смотрят
    } пустым отсутствующим взглядом и, похоже, совершенно не реагирует ни на что. { GENDER($a3) ->
       *[male] Он может
        [female] Она может
        [neuter] Оно может
        [plural] Они могут
    } скоро прийти в себя.
# machine draft
visible-scarring-you-can-look-again-to = { $a1 } { $a2 } заметные шрамы, вы можете посмотреть ещё раз, чтобы рассмотреть их ближе...
# machine draft
several-bad-scars-you-can-look-again = { $a1 } { $a2 } несколько тяжёлых шрамов, вы можете посмотреть ещё раз, чтобы рассмотреть их ближе...
# machine draft
significantly-disfiguring-scarring-you-c = <i>{ CAPITALIZE(CASE($a1, "nom")) } { GENDER($a2) ->
       *[male] имеет
        [female] имеет
        [neuter] имеет
        [plural] имеют
    } значительные обезображивающие шрамы, вы можете посмотреть ещё раз, чтобы рассмотреть ближе...</i>
# BandaStation: code/modules/mob/living/carbon/examine.dm
just-absolutely-fucked-up-you-can-look = <b><i>{ $a1 } выглядит абсолютно ужасно; вы можете осмотреть подробнее, чтобы разглядеть шрамы...</i></b>
# machine draft
skin-has-rotted-into-a-sickly-green = Кожа { CASE($a1, "gen") } сгнила и приобрела болезненно-зелёный цвет.
# BandaStation: code/modules/mob/living/carbon/examine.dm
this-body-has-been-reduced-to-a = Это тело превратилось в гротескную шелуху.
# machine draft
a-skilled-hand-has-mapped-this-ones = Умелая рука изучила внутреннее устройство этого. Будущие эксперименты над { CASE($a1, "ins") } пройдут гораздо легче. <b><i>Изысканно.</i></b>
# BandaStation: code/modules/mob/living/carbon/examine.dm
quirks = <b>Черты:</b> { $a1 }
# BandaStation: code/modules/mob/living/carbon/examine.dm
limp-and-unresponsive-there-are-no-signs = { $a1 } выглядит обмякло и не реагирует; но { $a3 } душа ещё может вернуться...
# BandaStation: code/modules/mob/living/carbon/examine.dm
limp-and-unresponsive-there-are-no-signs-2 = { $a1 } выглядит обмякло и не реагирует; нет признаков жизни...
# BandaStation: code/modules/mob/living/carbon/examine.dm
limp-and-unresponsive-there-are-no-signs-3 = { $a1 } выглядит обмякло и не реагирует; нет признаков жизни, и { $a3 } душа ушла...
# machine draft
holding-in = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } держит { CASE($a3, "acc") } в { CASE($a4, "pre") } { CASE($a5, "pre") }.
# machine draft
a-in-place-of = { $a1 } { $a2 } { $a3 } вместо { $a4 } { $a5 }.
# machine draft
text-6 = { $a1 } { $a2 } { $a3 } { $a4 }!
# BandaStation: code/modules/mob/living/carbon/examine.dm
eyes-are-glowing-with-an-unnatural-red = <B>{ $a1 } глаза светятся неестественной красной аурой!</B>
# BandaStation: code/modules/mob/living/carbon/examine.dm
eyes-are-bloodshot = <B>{ $a1 } глаза налиты кровью!</B>
# BandaStation: code/modules/mob/living/carbon/examine.dm
with-attached = {" "}с прикрепленными: { $a1 }
# machine draft
wearing = { $a1 } { $a2 } носит { $a3 }{ $a4 }.
# machine draft
wearing-on-head = { $a1 } { $a2 } { CASE($a3, "acc") } на { $a4 } голове.
# machine draft
on-face = { $a1 } { $a2 } { $a3 } на { $a4 } лице.
# machine draft
wearing-around-neck = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, с { CASE($a3, "ins") } на шее { CASE($a4, "gen") }.
# machine draft
covering-eyes = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { $a3 }, закрывающий глаза { CASE($a4, "gen") }.
# machine draft
on-ears = { $a1 } { $a2 } { $a3 } на { $a4 } ушах.
# BandaStation: code/modules/mob/living/carbon/examine.dm
wearing-2 = { $a1 } носит { $a3 }.
# machine draft
carrying-on = { $a1 } { $a2 } { $a3 } на { $a4 } { $a5 }.
# machine draft
on-back = { $a1 } { $a2 } { $a3 } на { $a4 } спине.
# machine draft
in-place-of = { $a1 } { $a2 } { $a3 } вместо { $a4 } { $a5 }.
# machine draft
on-hands = { $a1 } { $a2 } { $a3 } на { $a4 } руках.
# machine draft
stained-hand = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { $a3 }{ $a4 }-пятнистая рука{ $a5 }!
# machine draft
blood-stained-hand = { $a1 } { $a2 } { $a3 }окровавленную руку{ $a4 }!
# machine draft
about-waist = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { $a3 } вокруг { CASE($a4, "gen") } талии.
# machine draft
wearing-on-feet = { $a1 } { $a2 } { CASE($a3, "acc") } на { $a4 } ногах.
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
text-11 = { $a1 } { $a2 } { $a3 }.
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
