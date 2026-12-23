# BandaStation: code/modules/mob/living/basic/space_fauna/regal_rat/regal_rat.dm
all-rise-for-ascendant-to-the-throne = Всем встать! { $a1 } восходит на трон в { $a2 }.
# BandaStation: code/modules/mob/living/basic/space_fauna/regal_rat/regal_rat.dm
sentient-rat-created = Появилась разумная крыса
# machine draft
who-is-this-foolish-false-king-this = Кто этот глупый лжекороль? Этому не бывать!
# machine draft
this-is-your-king-long-live-majesty = Это ваш король. Да здравствует его величество!
# machine draft
this-is-a-false-king-strike-down = Это лжекороль! Сразите самозванца!
# machine draft
the = { $a1 ->
        [Bojar] боярин
        [Emperor] император
        [King] король
        [Lord] лорд
        [Master] повелитель
        [Overlord] владыка
        [Prince] принц
        [Shogun] сёгун
        [Supreme] верховный вождь
        [Tsar] царь
       *[other] { $a1 }
    } { $a2 ->
        [Cheese] Сыра
        [Garbage] Мусора
        [Maintenance] Техов
        [Miasma] Миазмов
        [Plague] Чумы
        [Trash] Помоек
        [Vermin] Паразитов
       *[other] { $a2 }
    }, по прозвищу «{ $a3 ->
        [Brute] Громила
        [Foul] Мерзкий
        [Great] Великий
        [Grey] Серый
        [Horrible] Ужасный
        [Populator] Плодовитый
        [Powerful] Могучий
        [Quiet] Тихий
        [Vain] Тщеславный
       *[other] Большая шишка всех заблудших тварей
    }»
    .gen = { $a1 ->
        [Bojar] боярина
        [Emperor] императора
        [King] короля
        [Lord] лорда
        [Master] повелителя
        [Overlord] владыки
        [Prince] принца
        [Shogun] сёгуна
        [Supreme] верховного вождя
        [Tsar] царя
       *[other] { $a1 }
    } { $a2 ->
        [Cheese] Сыра
        [Garbage] Мусора
        [Maintenance] Техов
        [Miasma] Миазмов
        [Plague] Чумы
        [Trash] Помоек
        [Vermin] Паразитов
       *[other] { $a2 }
    }, по прозвищу «{ $a3 ->
        [Brute] Громила
        [Foul] Мерзкий
        [Great] Великий
        [Grey] Серый
        [Horrible] Ужасный
        [Populator] Плодовитый
        [Powerful] Могучий
        [Quiet] Тихий
        [Vain] Тщеславный
       *[other] Большая шишка всех заблудших тварей
    }»
    .dat = { $a1 ->
        [Bojar] боярину
        [Emperor] императору
        [King] королю
        [Lord] лорду
        [Master] повелителю
        [Overlord] владыке
        [Prince] принцу
        [Shogun] сёгуну
        [Supreme] верховному вождю
        [Tsar] царю
       *[other] { $a1 }
    } { $a2 ->
        [Cheese] Сыра
        [Garbage] Мусора
        [Maintenance] Техов
        [Miasma] Миазмов
        [Plague] Чумы
        [Trash] Помоек
        [Vermin] Паразитов
       *[other] { $a2 }
    }, по прозвищу «{ $a3 ->
        [Brute] Громила
        [Foul] Мерзкий
        [Great] Великий
        [Grey] Серый
        [Horrible] Ужасный
        [Populator] Плодовитый
        [Powerful] Могучий
        [Quiet] Тихий
        [Vain] Тщеславный
       *[other] Большая шишка всех заблудших тварей
    }»
    .acc = { $a1 ->
        [Bojar] боярина
        [Emperor] императора
        [King] короля
        [Lord] лорда
        [Master] повелителя
        [Overlord] владыку
        [Prince] принца
        [Shogun] сёгуна
        [Supreme] верховного вождя
        [Tsar] царя
       *[other] { $a1 }
    } { $a2 ->
        [Cheese] Сыра
        [Garbage] Мусора
        [Maintenance] Техов
        [Miasma] Миазмов
        [Plague] Чумы
        [Trash] Помоек
        [Vermin] Паразитов
       *[other] { $a2 }
    }, по прозвищу «{ $a3 ->
        [Brute] Громила
        [Foul] Мерзкий
        [Great] Великий
        [Grey] Серый
        [Horrible] Ужасный
        [Populator] Плодовитый
        [Powerful] Могучий
        [Quiet] Тихий
        [Vain] Тщеславный
       *[other] Большая шишка всех заблудших тварей
    }»
    .ins = { $a1 ->
        [Bojar] боярином
        [Emperor] императором
        [King] королём
        [Lord] лордом
        [Master] повелителем
        [Overlord] владыкой
        [Prince] принцем
        [Shogun] сёгуном
        [Supreme] верховным вождём
        [Tsar] царём
       *[other] { $a1 }
    } { $a2 ->
        [Cheese] Сыра
        [Garbage] Мусора
        [Maintenance] Техов
        [Miasma] Миазмов
        [Plague] Чумы
        [Trash] Помоек
        [Vermin] Паразитов
       *[other] { $a2 }
    }, по прозвищу «{ $a3 ->
        [Brute] Громила
        [Foul] Мерзкий
        [Great] Великий
        [Grey] Серый
        [Horrible] Ужасный
        [Populator] Плодовитый
        [Powerful] Могучий
        [Quiet] Тихий
        [Vain] Тщеславный
       *[other] Большая шишка всех заблудших тварей
    }»
    .pre = { $a1 ->
        [Bojar] боярине
        [Emperor] императоре
        [King] короле
        [Lord] лорде
        [Master] повелителе
        [Overlord] владыке
        [Prince] принце
        [Shogun] сёгуне
        [Supreme] верховном вожде
        [Tsar] царе
       *[other] { $a1 }
    } { $a2 ->
        [Cheese] Сыра
        [Garbage] Мусора
        [Maintenance] Техов
        [Miasma] Миазмов
        [Plague] Чумы
        [Trash] Помоек
        [Vermin] Паразитов
       *[other] { $a2 }
    }, по прозвищу «{ $a3 ->
        [Brute] Громила
        [Foul] Мерзкий
        [Great] Великий
        [Grey] Серый
        [Horrible] Ужасный
        [Populator] Плодовитый
        [Powerful] Могучий
        [Quiet] Тихий
        [Vain] Тщеславный
       *[other] Большая шишка всех заблудших тварей
    }»
    .gender = male
# machine draft
already-dead = уже мертво!
# machine draft
one-of-your-soldiers = это ваш солдат!
# machine draft
licked = облизано
# machine draft
you-feel-full = вы сыты!
# machine draft
starts-licking-passionately = { CAPITALIZE(CASE($a1, "nom")) } начинает страстно лизать { CASE($a2, "acc") }!
# machine draft
you-start-licking = Вы начинаете лизать { CASE($a1, "acc") }...
# machine draft
you-hear-a-disgusting-slurping-sound = Вы слышите отвратительное чавканье...
