# machine draft
text = { $a1 } { $a2 }
# BandaStation: code/modules/surgery/organs/_organ.dm
seems-to-be-malfunctioning = { CAPITALIZE(CASE($a1, "nom")) }, кажется, работает неисправно.
# BandaStation: code/modules/surgery/organs/_organ.dm
is-starting-to-look-discolored = { CAPITALIZE(CASE($a1, "nom")) } начинает обесцвечиваться.
# machine draft
it-should-be-inserted-in-the = Это нужно вставить в { CASE($a1, "acc") }.
# BandaStation: code/modules/surgery/organs/_organ.dm
remove-surgically = Удалить хирургическим путем.
# BandaStation: code/modules/surgery/organs/_organ.dm
repair-or-replace-surgically = Проведение операции или замена хирургическим путем.
# BandaStation: code/modules/surgery/organs/_organ.dm
damaged = { $a1 }% повреждено
# BandaStation: code/modules/surgery/organs/_organ.dm
non-functional = Не функционирует
# BandaStation: code/modules/surgery/organs/_organ.dm
severely-damaged = Сильно поврежден
# BandaStation: code/modules/surgery/organs/_organ.dm
treat-with-rest-or-use-specialty-medicat = Лечение покоем или принятием специальных препаратов.
# BandaStation: code/modules/surgery/organs/_organ.dm
repair-surgically-or-use-specialty-medic = Проведение операции или принятие специальных препаратов.
# BandaStation: code/modules/surgery/organs/_organ.dm
mildly-damaged = Слегка поврежден
# BandaStation: code/modules/surgery/organs/_organ.dm
treat-with-rest = Лечение покоем.
# BandaStation: code/modules/surgery/organs/_organ.dm
use-specialty-medication = Принятие специальных препаратов.
# machine draft
feels-a-bit-off = { $a1 ->
        [It] Внутри что-то ощущается не так.
       *[other] { WORD($a1) }: что-то не так.
    }
# BandaStation: code/modules/clothing/clothing.dm
it = Защищает
# machine draft
feels-terrible = { $a1 ->
        [It] Внутри что-то ужасно болит!
       *[other] { WORD($a1) }: ужасная боль!
    }
# machine draft
you-feel-it-unwise-to-eat-while = Вы считаете неразумным есть { CASE($a1, "acc") } во время операции.
# machine draft
the-only-thing-you-could-think-of = Единственное, что вам приходит в голову сделать с { CASE($a1, "ins") } сейчас, - скормить это { CASE($a2, "dat") }, но это кажется неправильным.
# machine draft
lived-in-and-homely-proven-to-work = Обжитое и уютное. Проверено в работе. Должно принести хорошую цену на рынке.
# machine draft
organ = орган
    .gen = органа
    .dat = органу
    .acc = орган
    .ins = органом
    .pre = органе
    .gender = male
# machine draft
harmful-foreign-body = { $a1 }Вредное инородное тело{ $a2 }
# machine draft
emp-derived-failure = { $a1 }Отказ из-за ЭМИ{ $a2 }
