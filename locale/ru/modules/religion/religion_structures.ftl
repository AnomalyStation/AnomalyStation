# machine draft
is-buckled-to = { CAPITALIZE(CASE($a1, "nom")) } пристёгнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к { CASE($a2, "dat") }!
# machine draft
you-try-to-coax-onto = Вы пытаетесь заманить { CASE($a1, "acc") } на { CASE($a2, "acc") }...
# BandaStation: code/game/objects/items/cards_ids.dm
you-examine-closer-and-note-the-followin = <i>Вы рассматриваете { CASE($a1, "acc") } ближе, и подмечаете...</i>
# machine draft
deity = Божество: { $a1 }.
# machine draft
religion = Религия: { $a1 }.
# machine draft
bible = Библия: { $a1 }.
# machine draft
sect = Секта: { $a1 }.
# machine draft
favor = Милость: { $a1 }.
# machine draft
chaplains = Священники: { $a1 }.
# machine draft
consumes-the-magic-within-itself-and-qui = { CAPITALIZE(CASE($a1, "nom")) } поглощает магию внутри себя и быстро разлагается в гниль!
# machine draft
can-only-be-moved-by-important-followers = { CAPITALIZE(CASE($a1, "nom")) } могут двигать только важные последователи { CASE($a2, "gen") }.
# machine draft
try-as-you-may-youre-seemingly-unable = Как ни пытайтесь, вы, похоже, не можете поднять { CASE($a1, "acc") }!
# machine draft
you-cannot-pick-up-it-seems-you = Вы не можете поднять { CASE($a1, "acc") }. Похоже, для этого вы недостаточно важны для { CASE($a2, "gen") }.
