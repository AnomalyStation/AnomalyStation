# machine draft
there-are-no-restylable-features-there = Там нет черт, которые можно изменить!
# machine draft
this-tool-is-incompatible-with-the = Этот инструмент несовместим с { CASE($a1, "ins") }!
# machine draft
select-a-new-style = Выберите новый стиль
# BandaStation: code/modules/mob/living/carbon/human/species_types/felinid.dm
grooming = Уход за собой
# machine draft
tries-to-change = { CAPITALIZE(CASE($a1, "nom")) } пытается изменить { CASE($a3, "acc") }{ $a2 ->
        [his] {""}
        [her] {""}
        [their] {""}
        [its] {""}
       *[other] {" "}у { $a2 }
    }.
# machine draft
you-try-to-change = Вы пытаетесь изменить { CASE($a2, "acc") } у { $a1 ->
        [your] вас
       *[other] { $a1 }
    }.
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
successfully-changes = { CAPITALIZE(CASE($a1, "nom")) } успешно меняет { CASE($a3, "acc") }{ $a2 ->
        [his] {""}
        [her] {""}
        [their] {""}
        [its] {""}
       *[other] {" "}у { $a2 }
    }.
# machine draft
you-successfully-change = Вы успешно меняете { CASE($a2, "acc") } у { $a1 ->
        [your] вас
       *[other] { $a1 }
    }.
# machine draft
s = { CASE($a1, "gen") }
