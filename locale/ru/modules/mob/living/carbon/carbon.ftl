# machine draft
removing-tourniquet = снятие жгута...
# machine draft
tourniquet-removed = жгут снят
# BandaStation: code/modules/mob/living/carbon/carbon.dm
attempts-to-unbuckle-self = { CAPITALIZE(CASE($a1, "nom")) } пытается отстегнуть себя!
# machine draft
you-attempt-to-unbuckle-yourself-this-wi = Вы пытаетесь отстегнуться... (Это займёт около { $a1 }, и вы должны стоять неподвижно.)
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-fail-to-unbuckle-yourself = Вам не удалось отстегнуть себя!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
youre-already-attempting-to-remove = Вы уже пытаетесь снять { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
attempts-to-remove = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-attempt-to-remove-this-will-take = Вы пытаетесь снять { CASE($a1, "acc") }... (Это займет примерно { $a2 }, и вы не должны двигаться.)
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-fail-to-remove = Вам не удалось снять { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
is-trying-to-break = { CAPITALIZE(CASE($a1, "nom")) } пытается сломать { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-attempt-to-break-this-will-take = Вы пытаетесь сломать { CASE($a1, "acc") }... (Это займер примерно 5 секунд, и вы не должны двигаться.)
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-fail-to-break = Вам не удалось сломать { CASE($a1, "acc") }!
# machine draft
manages-to = { CAPITALIZE(CASE($a1, "nom")) } умудряется { $a2 ->
        [break] сломать
       *[other] снять
    } { CASE($a3, "acc") }!
# machine draft
you-successfully = Вы успешно { $a1 ->
        [break] ломаете
       *[other] снимаете
    } { CASE($a2, "acc") }.
# BandaStation: code/modules/mob/living/carbon/carbon.dm
dry-heaves = { CAPITALIZE(CASE($a1, "nom")) } всухую тужится!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-try-to-throw-up-but-theres = Вы пытаетесь блевать, но в желудке ничего нет!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
throws-up-all-over-self = { CAPITALIZE(CASE($a1, "nom")) } блюет на себя!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-throw-up-all-over-yourself = Вы блюете на себя!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
throws-up = { CAPITALIZE(CASE($a1, "nom")) } блюет!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-throw-up = Вы блюете!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-are-unable-to-keep-the-down = Вы не можете удержать в себе { CASE($a1, "acc") } без желудка!
# BandaStation: code/datums/mutations/body.dm
you-get-a-headache = Ты ощущаешь головную боль.
# BandaStation: code/modules/mob/living/carbon/carbon.dm
gets-a-nosebleed = У { CASE($a1, "gen") } пошла кровь из носа.
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-get-a-nosebleed = У вас пошла кровь из носа.
# machine draft
you-feel-fit-again = Вы снова в форме!
# machine draft
you-suddenly-feel-blubbery = Вы вдруг чувствуете себя жирным!
# machine draft
crashes-into = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") }{ $a3 }!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
really-hard = {" "}с большой скоростью
# machine draft
you-violently-crash-into = Вы жестоко врезаетесь в { CASE($a1, "acc") }{ $a2 }!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
extra-hard = {" "}с большой скоростью
# machine draft
crashes-into-but-blocked-the-worst-of = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") }{ $a3 }, но { CASE($a4, "nom") } смягчает худшее!
# machine draft
crashes-into-but-was-able-to-stay = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") }{ $a3 }, но { CASE($a4, "dat") } удаётся устоять на ногах!
# machine draft
you-violently-crash-into-but-managed-to-2 = Вы с силой врезаетесь в { CASE($a1, "acc") }{ $a2 }, но { CASE($a3, "dat") } удаётся устоять на ногах!
# machine draft
crashes-into-knocking-them-both-over = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") }{ $a3 }, сбивая обоих с ног!
# machine draft
you-violently-crash-into-but-managed-to = Вы{ $a2 } врезаетесь в { CASE($a1, "acc") }, но { CASE($a3, "nom") } смягчает удар!
# machine draft
you-retrieve-some-of-s-internal-organs = Вы достаёте часть внутренних органов { CASE($a1, "gen") }!
