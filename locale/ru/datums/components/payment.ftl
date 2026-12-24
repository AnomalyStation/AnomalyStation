# machine draft
insufficient-funds-aborting = Недостаточно средств. Отмена.
# machine draft
holochip = голочип на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .gen = голочипа на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .dat = голочипу на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .acc = голочип на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .ins = голочипом на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .pre = голочипе на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .gender = male
# machine draft
purchase-completed-with-held = Покупка завершена с удерживаемым { CASE($a1, "ins") }.
# machine draft
no-card-found = Карта не найдена.
# machine draft
theres-no-account-detected-on-your-id = На вашей ID-карте не обнаружено счёта, как таинственно!
# machine draft
are-you-joking-you-dont-have-a = ТЫ ШУТИШЬ. У ТЕБЯ НЕТ БАНКОВСКОГО СЧЁТА НА ID, ИДИОТ.
# machine draft
id-card-lacks-a-bank-account-advancing = У ID-карты нет банковского счёта. Продолжаем.
# machine draft
no-account-found = Счёт не найден.
# machine draft
departmental-accounts-have-been-blacklis = Счета отделов внесены в чёрный список для личных расходов из-за растраты.
# machine draft
im-so-sorry-you-dont-seem-to = Мне так жаль... Похоже, у вас недостаточно денег.
# machine draft
you-moron-you-absolute-bafoon-you-insuff = ТЫ ТУПИЦА. ТЫ АБСОЛЮТНЫЙ БОЛВАН. ТЫ НЕВЫНОСИМЫЙ ИДИОТ. ТЫ БЕДЕН.
# machine draft
id-card-lacks-funds-aborting = На ID-карте не хватает средств. Отмена.
# machine draft
you-do-not-possess-the-funds-to = У вас нет средств на покупку этого.
# machine draft
needs = нужно { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }!
# machine draft
nanotrasen-usage-of-corporate-machinery = Нанотрейзен: использование корпоративного оборудования
# machine draft
deducted-from-your-account = С вашего счёта списано { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# machine draft
try-pulling-a-valid-id-space-cash = Попробуйте при использовании { CASE($a1, "gen") } тащить за собой действующую ID-карту, космокредиты, голочип или монету!
