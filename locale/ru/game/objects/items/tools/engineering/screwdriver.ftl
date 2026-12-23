# BandaStation: code/datums/components/seclight_attachable.dm
attached = прикрепление { CASE($a1, "gen") }
# machine draft
its-fitted-with-a-bit = Оснащён насадкой { CASE($a1, "gen") }.
# machine draft
is-stabbing-into-it-looks-like-trying = { CAPITALIZE(CASE($a1, "nom")) } вонзает { CASE($a2, "acc") } себе в { $a4 ->
        [temple] висок
       *[heart] сердце
    }! Похоже на попытку самоубийства!
# machine draft
is-putting-to-temple-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } приставляет { CASE($a2, "acc") } к виску. Похоже на попытку самоубийства!
# machine draft
is-pressing-against-head-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } прижимает { CASE($a2, "acc") } к голове! Похоже на попытку самоубийства!
