# machine draft
cannot-link-to-this-kind-of-shuttle = Невозможно привязаться к этому типу шаттла!
# machine draft
control-console-already-present = Консоль управления уже есть!
# machine draft
navigation-console-already-present = Навигационная консоль уже есть!
# machine draft
you-cannot-target-locations-while-in-tra = Вы не можете выбирать места, пока находитесь в транзите.
# machine draft
you-must-link-the-console-to-a = Сначала нужно привязать консоль к шаттлу.
# machine draft
console = консоль { $a1 }
    .gen = консоли { $a1 }
    .dat = консоли { $a1 }
    .acc = консоль { $a1 }
    .ins = консолью { $a1 }
    .pre = консоли { $a1 }
    .gender = female
# machine draft
navigation-computer = навигационный компьютер { $a1 }
    .gen = навигационного компьютера { $a1 }
    .dat = навигационному компьютеру { $a1 }
    .acc = навигационный компьютер { $a1 }
    .ins = навигационным компьютером { $a1 }
    .pre = навигационном компьютере { $a1 }
    .gender = male
# machine draft
old = { GENDER($a1) ->
        [female] старая
        [neuter] старое
        [plural] старые
       *[male] старый
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] старой
        [neuter] старого
        [plural] старых
       *[male] старого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] старой
        [neuter] старому
        [plural] старым
       *[male] старому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] старую
        [neuter] старое
        [plural] старые
       *[male] старый
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] старой
        [neuter] старым
        [plural] старыми
       *[male] старым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] старой
        [neuter] старом
        [plural] старых
       *[male] старом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
