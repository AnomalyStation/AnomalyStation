# machine draft
a-trail-of = Здесь { $a1 }след { CASE($a2, "gen") }.
# machine draft
dried = засохший{" "}
# machine draft
text = { WORD($a1) } { CASE($a2, "gen") }
    .gen = { CASE($a1, "gen") } { CASE($a2, "gen") }
    .dat = { CASE($a1, "dat") } { CASE($a2, "gen") }
    .acc = { CASE($a1, "acc") } { CASE($a2, "gen") }
    .ins = { CASE($a1, "ins") } { CASE($a2, "gen") }
    .pre = { CASE($a1, "pre") } { CASE($a2, "gen") }
    .gender = { GENDER($a1) }
# machine draft
with-suffix = { WORD($a2) } { CASE($a1, "gen") }
    .gen = { CASE($a2, "gen") } { CASE($a1, "gen") }
    .dat = { CASE($a2, "dat") } { CASE($a1, "gen") }
    .acc = { CASE($a2, "acc") } { CASE($a1, "gen") }
    .ins = { CASE($a2, "ins") } { CASE($a1, "gen") }
    .pre = { CASE($a2, "pre") } { CASE($a1, "gen") }
    .gender = { GENDER($a2) }
# machine draft
dry = { $a1 ->
        [rotting] { GENDER($a2) ->
            [female] гниющая
            [neuter] гниющее
            [plural] гниющие
           *[other] гниющий
        }
       *[dried] { GENDER($a2) ->
            [female] засохшая
            [neuter] засохшее
            [plural] засохшие
           *[other] засохший
        }
    } { CASE($a2, "nom") }
    .gen = { $a1 ->
        [rotting] { GENDER($a2) ->
            [female] гниющей
            [neuter] гниющего
            [plural] гниющих
           *[other] гниющего
        }
       *[dried] { GENDER($a2) ->
            [female] засохшей
            [neuter] засохшего
            [plural] засохших
           *[other] засохшего
        }
    } { CASE($a2, "gen") }
    .dat = { $a1 ->
        [rotting] { GENDER($a2) ->
            [female] гниющей
            [neuter] гниющему
            [plural] гниющим
           *[other] гниющему
        }
       *[dried] { GENDER($a2) ->
            [female] засохшей
            [neuter] засохшему
            [plural] засохшим
           *[other] засохшему
        }
    } { CASE($a2, "dat") }
    .acc = { $a1 ->
        [rotting] { GENDER($a2) ->
            [female] гниющую
            [neuter] гниющее
            [plural] гниющие
           *[other] гниющий
        }
       *[dried] { GENDER($a2) ->
            [female] засохшую
            [neuter] засохшее
            [plural] засохшие
           *[other] засохший
        }
    } { CASE($a2, "acc") }
    .ins = { $a1 ->
        [rotting] { GENDER($a2) ->
            [female] гниющей
            [neuter] гниющим
            [plural] гниющими
           *[other] гниющим
        }
       *[dried] { GENDER($a2) ->
            [female] засохшей
            [neuter] засохшим
            [plural] засохшими
           *[other] засохшим
        }
    } { CASE($a2, "ins") }
    .pre = { $a1 ->
        [rotting] { GENDER($a2) ->
            [female] гниющей
            [neuter] гниющем
            [plural] гниющих
           *[other] гниющем
        }
       *[dried] { GENDER($a2) ->
            [female] засохшей
            [neuter] засохшем
            [plural] засохших
           *[other] засохшем
        }
    } { CASE($a2, "pre") }
    .gender = { GENDER($a2) }
