# machine draft
makes-a-hard-landing-on-but-remains = { CAPITALIZE(CASE($a1, "nom")) } жёстко приземляется на { CASE($a2, "acc") }, но остаётся невредим от падения{ $a3 }.
# BandaStation: code/modules/mob/living/living.dm
and-stays-on-feet = {" "}оставаясь на своих ногах
# BandaStation: code/modules/mob/living/living.dm
by-tucking-in-rolling-into-the-landing = {" "}группируясь и делая перекат
# BandaStation: code/modules/mob/living/living.dm
while-landing-on-your-feet = {" "}оставаясь на своих ногах
# BandaStation: code/modules/mob/living/living.dm
by-tucking-in-and-rolling-into-the = {" "}группируясь и делая перекат
# BandaStation: code/modules/mob/living/living.dm
makes-a-hard-landing-on-but-lands = { CAPITALIZE(CASE($a1, "nom")) } жестко падает на { CASE($a2, "acc") }, но благополучно приземляется своими ногами!
# BandaStation: code/modules/mob/living/living.dm
you-make-a-hard-landing-on-but = Вы жестко падаете на { CASE($a1, "acc") }, но благополучно приземляетесь своими ногами!
# BandaStation: code/modules/mob/living/living.dm
makes-a-hard-landing-on-landing-on = { CAPITALIZE(CASE($a1, "nom")) } жестко падает на { CASE($a2, "acc") } и болезненно приземляется на свои ноги!
# BandaStation: code/modules/mob/living/living.dm
you-make-a-hard-landing-on-and = Вы жестко падаете на { CASE($a1, "acc") } и инстиктивно приземляетесь на ноги - болезненно!
# BandaStation: code/modules/mob/living/living.dm
is-restrained-you-cannot-push-past = { CAPITALIZE(CASE($a1, "nom")) } сдерживается, вы не можете протолкнуться сквозь.
# BandaStation: code/modules/mob/living/living.dm
is-restraining-you-cannot-push-past = { CAPITALIZE(CASE($a1, "nom")) } сдерживает { CASE($a2, "acc") }, вы не можете протолкнуться сквозь.
# BandaStation: code/modules/mob/living/living.dm
pulls-from-s-grip = { CAPITALIZE(CASE($a1, "nom")) } оттаскивает { CASE($a2, "acc") } из захвата { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/living.dm
pulls-you-from-s-grip = { CAPITALIZE(CASE($a1, "nom")) } оттаскивает вас из захвата { CASE($a2, "gen") }
# BandaStation: code/modules/mob/living/living.dm
you-pull-from-s-grip = Вы оттаскиваете { CASE($a1, "acc") } из захвата { CASE($a2, "gen") }
# machine draft
grabs = { CAPITALIZE(CASE($a1, "nom")) } { $a3 ->
        [passively] пассивно хватает { CASE($a2, "acc") }
       *[other] хватает { CASE($a2, "acc") } за руки
    }!
# machine draft
by-their-hands = их руками
# machine draft
passively = пассивно
# machine draft
grabs-you = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [passively] пассивно хватает вас
       *[other] хватает вас за руки
    }!
# machine draft
by-your-hands = вашими руками
# machine draft
you-grab = Вы { $a2 ->
        [passively] пассивно хватаете { CASE($a1, "acc") }
       *[other] хватаете { CASE($a1, "acc") } за руки
    }!
# BandaStation: code/modules/mob/living/living.dm
grabs-passively = { CAPITALIZE(CASE($a1, "nom")) } пассивно хватает { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/living.dm
grabs-you-passively = { CAPITALIZE(CASE($a1, "nom")) } пассивно хватает вас!
# BandaStation: code/modules/mob/living/living.dm
you-grab-passively = Вы пассивно хватаете { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/living.dm
your-immortal-body-is-keeping-you-alive = Ваше бессмертное тело не даёт вам умереть! Пока вы не нажмёте кнопку на экране.
# BandaStation: code/modules/mob/living/living.dm
you-are-unable-to-succumb-to-death = Вы не можете сдаться смерти! Эта жизнь продолжается.
# BandaStation: code/modules/mob/living/living.dm
you-have-given-up-life-and-succumbed = Вы сдались и отдались смерти.
# BandaStation: code/modules/mob/living/living.dm
you-are-already-sleeping = Вы уже спите!
# BandaStation: code/modules/mob/living/living.dm
you-sure-you-want-to-sleep-for = Вы уверены, что хотите немного поспать?
# BandaStation: code/modules/mob/living/living.dm
sleep = Сон
# BandaStation: code/game/objects/items/cards_ids.dm
yes = Да
# BandaStation: code/game/objects/items/cards_ids.dm
no = Нет
# BandaStation: code/modules/mob/living/living.dm
you-will-now-try-to-stay-lying = Вы будете пытаться лежать на полу.
# BandaStation: code/modules/mob/living/living.dm
you-will-now-lay-down-as-soon = Вы ляжете на пол как только это станет возможным.
# BandaStation: code/modules/mob/living/living.dm
you-lay-down = Вы ложитесь.
# BandaStation: code/modules/mob/living/living.dm
you-will-now-try-to-remain-standing = Вы будете пытаться встать с пола.
# BandaStation: code/modules/mob/living/living.dm
you-will-now-stand-up-as-soon = Вы встанете с пола как только это станет возможным.
# BandaStation: code/modules/mob/living/living.dm
you-stand-up = Вы встаете.
# BandaStation: code/modules/mob/living/living.dm
side = бок
# machine draft
scratches = { CAPITALIZE(CASE($a1, "nom")) } чешет себе { CASE($a3, "acc") }.
# machine draft
your-itches-you-scratch-it = У вас чешется { CASE($a1, "nom") }. Вы чешете это место.
# machine draft
your-itches = { CAPITALIZE(CASE($a1, "nom")) } чешется.{" "}
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult.dm
breaks-free-of-s-grip = { CAPITALIZE(CASE($a1, "nom")) } вырывается из хватки { CASE($a2, "gen") }!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult.dm
you-break-free-of-s-grip = Вы вырываетесь из хватки { CASE($a1, "gen") }!
# BandaStation: code/modules/mob/living/living.dm
breaks-free-of-your-grip = { CAPITALIZE(CASE($a1, "nom")) } вырывается из вашей хватки!
# BandaStation: code/modules/mob/living/living.dm
struggles-as-they-fail-to-break-free = { CAPITALIZE(CASE($a1, "nom")) } неуспешно пытается вырваться из хватки { CASE($a2, "gen") }!
# BandaStation: code/modules/mob/living/living.dm
you-struggle-as-you-fail-to-break = Вы неуспешно пытаетесь вырваться из хватки { CASE($a1, "gen") }!
# BandaStation: code/modules/mob/living/living.dm
struggles-as-they-fail-to-break-free-2 = { CAPITALIZE(CASE($a1, "nom")) } неуспешно пытается вырваться из вашей хватки!
# BandaStation: code/modules/mob/living/living.dm
you-are-unable-to-fire-this = Вы не можете стрелять из этого!
# BandaStation: code/modules/mob/living/living.dm
you-try-to-fire-but-cant-use = Вы пытаетесь выстрелить из { CASE($a1, "gen") }, но не можете нажать на курок!
# BandaStation: code/modules/mob/living/living.dm
dives-out-of-s-way = { CAPITALIZE(CASE($a1, "nom")) } выпрыгивает с пути { CASE($a2, "gen") }!
# BandaStation: code/modules/mob/living/living.dm
stumbles-over = { CAPITALIZE(CASE($a1, "nom")) } оступается об { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/living.dm
jumps-out-of-s-path = { CAPITALIZE(CASE($a1, "nom")) } отпрыгивает с пути { CASE($a2, "gen") }!
# BandaStation: code/modules/mob/living/living.dm
trips-over-and-falls = { CAPITALIZE(CASE($a1, "nom")) } спотыкается об { CASE($a2, "acc") } и падает!
# BandaStation: code/modules/mob/living/living.dm
topples-over = { CAPITALIZE(CASE($a1, "nom")) } опрокидывается об { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/living.dm
leaps-out-of-s-way = { CAPITALIZE(CASE($a1, "nom")) } выпрыгивает с пути { CASE($a2, "gen") }!
# machine draft
text = { $a1 } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
# BandaStation: code/modules/mob/living/living.dm
is-thrown-violently-into-smashing-throug = { CAPITALIZE(CASE($a1, "nom")) } с силой отбрасывается в { CASE($a2, "acc") }, пробиваясь насквозь!
# BandaStation: code/modules/mob/living/living.dm
youre-thrown-violently-into-smashing-thr = Вас с силой отбрасывает в { CASE($a1, "acc") }, пробиваясь насквозь!
# BandaStation: code/modules/mob/living/living.dm
you-feel-a-bit-nauseous-for-just = Вы на мгновение чувствуете легкую тошноту.
# machine draft
what-mood-event = Какое событие настроения?
# machine draft
add-mood-event = Добавить событие настроения
# machine draft
remove-mood-event = Убрать событие настроения
# BandaStation: code/modules/mob/living/living.dm
the-lazarus-injector-has-brought-you-bac = Вы вернулись к жизни благодаря инъектору лазаруса! Вы теперь дружественны ко всем.
# machine draft
serve-and-assist-in-completing-goals-at = Служите { CASE($a1, "dat") } и любой ценой помогайте { CASE($a2, "dat") } в достижении целей.
# BandaStation: code/modules/mob/living/living.dm
you-have-been-revived-by-a-malfunctionin = Вы вернулись к жизни благодаря неисправному инъектору лазаруса! Вы теперь слуга того, кто вас вернул к жизни.
# BandaStation: code/modules/mob/living/living.dm
its-impossible-to-tell-whether-this-pers = Невозможно сказать, качается ли эта личность.
# machine draft
text-2 = { $a1 } { $a2 }
# machine draft
youd-estimate-fitness-level-at-about = Вы бы оценили { WORD($a1) } уровень физической формы примерно в...
# BandaStation: code/modules/mob/living/living.dm
what = Что?!? { $a1 }???
# machine draft
youd-estimate-fitness-level-at-about-2 = Вы бы оценили { WORD($a1) } уровень физической формы примерно в { $a2 }. { $a3 }
# BandaStation: code/modules/mob/living/living.dm
pathetic = Жалость.
# BandaStation: code/modules/mob/living/living.dm
you-are-not-conscious-enough-for-this = Вы должны быть дееспособны!
# BandaStation: code/modules/mob/living/living.dm
you-are-incapacitated-at-the-moment = Вы сейчас недееспособны!
# BandaStation: code/modules/mob/living/living.dm
you-dont-have-the-mobility-for-this = Вы сейчас недостаточно мобильны!
# BandaStation: code/modules/mob/living/living.dm
you-hands-are-blocked-for-this-action = Ваши руки сейчас недоступны!
# BandaStation: code/modules/mob/living/living.dm
you-dont-have-the-hands-for-this = У вас нет рук!
# BandaStation: code/modules/mob/living/living.dm
you-are-too-far-away = Вы слишком далеко!
# BandaStation: code/modules/mob/living/living.dm
you-wouldnt-fit = Вы не влезаете!
# BandaStation: code/game/turfs/closed/walls.dm
you-dont-have-the-dexterity-to-do = У вас недостаточно ловкости для этого!
# BandaStation: code/modules/mob/living/living.dm
you-cant-comprehend-any-of-this = Вы ничего здесь не понимаете!
# BandaStation: code/modules/mob/living/living.dm
you-need-more-light-to-do-this = Вам нужно больше света!
# BandaStation: code/modules/mob/living/living.dm
you-need-gravity-to-do-this = Вам нужна гравитация!
# machine draft
you-brace-for-the-fall-you-make = Вы группируетесь перед падением. Вы жёстко приземляетесь на { CASE($a1, "acc") }, но остаётесь невредимы{ $a2 }.
# machine draft
what-speech-impediment = Какой дефект речи?
# machine draft
impede-speech = Нарушить речь
# machine draft
how-long-should-it-last-in-seconds = Сколько это должно длиться (в секундах)? Максимум - бесконечная длительность.
# machine draft
duration = Длительность
# machine draft
holding = В руках { CASE($a3, "nom") }
# machine draft
and = , а также { CASE($a1, "nom") }
# machine draft
text-3 = , { CASE($a1, "nom") }
# machine draft
you-can-also-see-on-the-photo = На фото также видно { CASE($a1, "acc") }{ $a2 }{ $a3 }
# machine draft
looking-a-bit-hurt = , вид немного потрёпанный
# machine draft
unknown-humanoid = неизвестный гуманоид
    .gen = неизвестного гуманоида
    .dat = неизвестному гуманоиду
    .acc = неизвестного гуманоида
    .ins = неизвестным гуманоидом
    .pre = неизвестном гуманоиде
    .gender = male
# machine draft
one-of-your-crew-was-captured-by = Один из членов вашего экипажа был захвачен враждебной организацией, и нам пришлось заплатить за него выкуп. Согласно регламенту мы изъяли часть средств станции, чтобы покрыть расходы.
# machine draft
nanotrasen-asset-protection = Служба защиты активов Nanotrasen
# machine draft
scoops-up = { CAPITALIZE(CASE($a1, "nom")) } подбирает { CASE($a2, "acc") }!
# machine draft
your-hands-are-full = Ваши руки заняты!
# machine draft
is-too-big-to-pick-up = { CAPITALIZE(CASE($a1, "nom")) } слишком велик{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] и
       *[other] {""}
    }, чтобы поднять!
# machine draft
is-buckled-to-something = { CAPITALIZE(CASE($a1, "nom")) } пристёгнут{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    } к чему-то!
# machine draft
starts-trying-to-scoop-up = { CAPITALIZE(CASE($a1, "nom")) } пытается подхватить { CASE($a2, "acc") } на руки!
# machine draft
you-start-trying-to-scoop-up = Вы пытаетесь подхватить { CASE($a1, "acc") } на руки...
# machine draft
starts-trying-to-scoop-you-up = { CAPITALIZE(CASE($a1, "nom")) } пытается подхватить вас на руки!
