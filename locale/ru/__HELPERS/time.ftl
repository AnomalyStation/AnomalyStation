# machine draft
right-now = прямо сейчас
# machine draft
second = { $a1 } { $a1 ->
        [one] секунду
        [few] секунды
        [many] секунд
       *[other] секунды
    }
# machine draft
and-second = {" "}и { $a1 } { $a1 ->
        [one] секунду
        [few] секунды
        [many] секунд
       *[other] секунды
    }
# machine draft
minute = { $a1 } { $a1 ->
        [one] минуту
        [few] минуты
        [many] минут
       *[other] минуты
    }{ $a3 }
# machine draft
and-minute = {" "}и { $a1 } { $a1 ->
        [one] минуту
        [few] минуты
        [many] минут
       *[other] минуты
    }
# machine draft
hour = { $a1 } { $a1 ->
        [one] час
        [few] часа
        [many] часов
       *[other] часа
    }{ $a3 }{ $a4 }
# machine draft
and-hour = {" "}и { $a1 } { $a1 ->
        [one] час
        [few] часа
        [many] часов
       *[other] часа
    }
# machine draft
day = { $a1 } { $a1 ->
        [one] день
        [few] дня
        [many] дней
       *[other] дня
    }{ $a3 }{ $a4 }{ $a5 }
