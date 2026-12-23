# BandaStation: code/modules/mob/living/living.dm
scoops-up = { CAPITALIZE(CASE($a1, "nom")) } подбирает { CASE($a2, "acc") }!
# machine draft
this-bee-is-homeless = У этой пчелы нет дома!
# machine draft
cannot-be-inserted-into-a-bees-genome = { CAPITALIZE(CASE($a1, "nom")) } нельзя вставить в геном пчелы!
# machine draft
already-has-this-chemical = В { CASE($a1, "pre") } уже есть этот химикат!
# machine draft
you-dont-have-enough-units-of-that = У вас недостаточно единиц этого химиката, чтобы изменить ДНК пчелы!
# machine draft
injects-s-genome-with-mutating-its-dna = { CAPITALIZE(CASE($a1, "nom")) } вводит геном { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }, мутируя его ДНК!
# machine draft
you-inject-s-genome-with-mutating-its = Вы вводите геном { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }, мутируя его ДНК!
# BandaStation: code/modules/mob/living/basic/farm_animals/bee/_bee.dm
eats-it-looks-like-trying-to-commit = { $a1 } eats { $a2 }! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!
# BandaStation: code/modules/mob/living/basic/vermin/mouse.dm
invalid-creature = недопустимое существо!
# machine draft
injects-with-royal-bee-jelly-causing-it = { CAPITALIZE(CASE($a1, "nom")) } вводит { CASE($a2, "dat") } маточное молочко, и пчела делится надвое — БОЛЬШЕ ПЧЁЛ!
# machine draft
you-inject-with-royal-bee-jelly-causing = Вы вводите { CASE($a1, "dat") } маточное молочко, и пчела делится надвое — БОЛЬШЕ ПЧЁЛ!
