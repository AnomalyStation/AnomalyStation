# machine draft
text = { WORD($a1) } { WORD($a2) }
# machine draft
text-2 = { WORD($a1) }-{ WORD($a2) } { WORD($a3) }
# machine draft
tactical = { GENDER($a1) ->
         [female] тактическая
         [neuter] тактическое
         [plural] тактические
        *[other] тактический
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] тактической
         [neuter] тактического
         [plural] тактических
        *[other] тактического
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] тактической
         [neuter] тактическому
         [plural] тактическим
        *[other] тактическому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] тактическую
         [neuter] тактическое
         [plural] тактические
        *[other] тактический
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] тактической
         [neuter] тактическим
         [plural] тактическими
        *[other] тактическим
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] тактической
         [neuter] тактическом
         [plural] тактических
        *[other] тактическом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
pyromantic = { GENDER($a1) ->
         [female] пиромантическая
         [neuter] пиромантическое
         [plural] пиромантические
        *[other] пиромантический
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] пиромантической
         [neuter] пиромантического
         [plural] пиромантических
        *[other] пиромантического
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] пиромантической
         [neuter] пиромантическому
         [plural] пиромантическим
        *[other] пиромантическому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] пиромантическую
         [neuter] пиромантическое
         [plural] пиромантические
        *[other] пиромантический
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] пиромантической
         [neuter] пиромантическим
         [plural] пиромантическими
        *[other] пиромантическим
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] пиромантической
         [neuter] пиромантическом
         [plural] пиромантических
        *[other] пиромантическом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
vampiric = { GENDER($a1) ->
         [female] вампирическая
         [neuter] вампирическое
         [plural] вампирические
        *[other] вампирический
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] вампирической
         [neuter] вампирического
         [plural] вампирических
        *[other] вампирического
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] вампирической
         [neuter] вампирическому
         [plural] вампирическим
        *[other] вампирическому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] вампирическую
         [neuter] вампирическое
         [plural] вампирические
        *[other] вампирический
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] вампирической
         [neuter] вампирическим
         [plural] вампирическими
        *[other] вампирическим
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] вампирической
         [neuter] вампирическом
         [plural] вампирических
        *[other] вампирическом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
soul = { CASE($a2, "nom") }, { $a1 ->
        [stealing] { GENDER($a2) ->
         [female] крадущая
         [neuter] крадущее
         [plural] крадущие
        *[other] крадущий
    } души
        [hungering] { GENDER($a2) ->
         [female] алчущая
         [neuter] алчущее
         [plural] алчущие
        *[other] алчущий
    } душ
       *[devouring] { GENDER($a2) ->
         [female] пожирающая
         [neuter] пожирающее
         [plural] пожирающие
        *[other] пожирающий
    } души
    }
    .gen = { CASE($a2, "gen") }, { $a1 ->
        [stealing] { GENDER($a2) ->
         [female] крадущей
         [neuter] крадущего
         [plural] крадущих
        *[other] крадущего
    } души
        [hungering] { GENDER($a2) ->
         [female] алчущей
         [neuter] алчущего
         [plural] алчущих
        *[other] алчущего
    } душ
       *[devouring] { GENDER($a2) ->
         [female] пожирающей
         [neuter] пожирающего
         [plural] пожирающих
        *[other] пожирающего
    } души
    }
    .dat = { CASE($a2, "dat") }, { $a1 ->
        [stealing] { GENDER($a2) ->
         [female] крадущей
         [neuter] крадущему
         [plural] крадущим
        *[other] крадущему
    } души
        [hungering] { GENDER($a2) ->
         [female] алчущей
         [neuter] алчущему
         [plural] алчущим
        *[other] алчущему
    } душ
       *[devouring] { GENDER($a2) ->
         [female] пожирающей
         [neuter] пожирающему
         [plural] пожирающим
        *[other] пожирающему
    } души
    }
    .acc = { CASE($a2, "acc") }, { $a1 ->
        [stealing] { GENDER($a2) ->
         [female] крадущую
         [neuter] крадущее
         [plural] крадущие
        *[other] крадущий
    } души
        [hungering] { GENDER($a2) ->
         [female] алчущую
         [neuter] алчущее
         [plural] алчущие
        *[other] алчущий
    } душ
       *[devouring] { GENDER($a2) ->
         [female] пожирающую
         [neuter] пожирающее
         [plural] пожирающие
        *[other] пожирающий
    } души
    }
    .ins = { CASE($a2, "ins") }, { $a1 ->
        [stealing] { GENDER($a2) ->
         [female] крадущей
         [neuter] крадущим
         [plural] крадущими
        *[other] крадущим
    } души
        [hungering] { GENDER($a2) ->
         [female] алчущей
         [neuter] алчущим
         [plural] алчущими
        *[other] алчущим
    } душ
       *[devouring] { GENDER($a2) ->
         [female] пожирающей
         [neuter] пожирающим
         [plural] пожирающими
        *[other] пожирающим
    } души
    }
    .pre = { CASE($a2, "pre") }, { $a1 ->
        [stealing] { GENDER($a2) ->
         [female] крадущей
         [neuter] крадущем
         [plural] крадущих
        *[other] крадущем
    } души
        [hungering] { GENDER($a2) ->
         [female] алчущей
         [neuter] алчущем
         [plural] алчущих
        *[other] алчущем
    } душ
       *[devouring] { GENDER($a2) ->
         [female] пожирающей
         [neuter] пожирающем
         [plural] пожирающих
        *[other] пожирающем
    } души
    }
    .gender = { GENDER($a2) }
# machine draft
thunderfury-blessed = Громовая Ярость, { GENDER($a1) ->
         [female] благословенная
         [neuter] благословенное
         [plural] благословенные
        *[other] благословенный
    } { CASE($a1, "nom") }
    .gen = Громовая Ярость, { GENDER($a1) ->
         [female] благословенной
         [neuter] благословенного
         [plural] благословенных
        *[other] благословенного
    } { CASE($a1, "gen") }
    .dat = Громовая Ярость, { GENDER($a1) ->
         [female] благословенной
         [neuter] благословенному
         [plural] благословенным
        *[other] благословенному
    } { CASE($a1, "dat") }
    .acc = Громовая Ярость, { GENDER($a1) ->
         [female] благословенную
         [neuter] благословенное
         [plural] благословенные
        *[other] благословенный
    } { CASE($a1, "acc") }
    .ins = Громовая Ярость, { GENDER($a1) ->
         [female] благословенной
         [neuter] благословенным
         [plural] благословенными
        *[other] благословенным
    } { CASE($a1, "ins") }
    .pre = Громовая Ярость, { GENDER($a1) ->
         [female] благословенной
         [neuter] благословенном
         [plural] благословенных
        *[other] благословенном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
