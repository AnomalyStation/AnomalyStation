# machine draft
begins-to-wrap-around-neck-too-tight = { CAPITALIZE(CASE($a1, "nom")) } начинает слишком туго обматывать { CASE($a2, "acc") } себе вокруг шеи! Похоже, это попытка покончить с собой!
# machine draft
begins-applying-to-neck = { CAPITALIZE(CASE($a1, "nom")) } начинает накладывать { CASE($a2, "acc") } { $a3 ->
        [his] себе на шею
        [her] себе на шею
        [its] себе на шею
        [their] себе на шею
       *[other] на шею { $a3 }
    }...
# machine draft
s = { CASE($a1, "gen") }
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
begins-applying-to-your-neck-that-cant = { CAPITALIZE(CASE($a1, "nom")) } начинает наносить { CASE($a2, "acc") } на вашу шею! Это не может быть хорошей идеей...!
# machine draft
you-feel-start-wrapping-something-tight = Вы чувствуете, как { $a1 } начинает туго обматывать что-то вокруг вашей шеи! Это вряд ли хорошая идея...!
# machine draft
begins-expertly-applying-to-own = { CAPITALIZE(CASE($a1, "nom")) } умело начинает накладывать { CASE($a2, "acc") } { $a3 ->
        [his] себе на { CASE($a4, "acc") }
        [her] себе на { CASE($a4, "acc") }
        [its] себе на { CASE($a4, "acc") }
        [their] себе на { CASE($a4, "acc") }
       *[other] на { CASE($a4, "acc") } { $a3 }
    }...
# machine draft
you-begin-expertly-applying-to-own-keepi = Вы начинаете умело накладывать { CASE($a1, "acc") } на { CASE($a3, "acc") } у { $a2 }, следуя голографическим подсказкам...
# machine draft
begins-expertly-applying-to-your = { CAPITALIZE(CASE($a1, "nom")) } умело начинает накладывать { CASE($a2, "acc") } вам на { CASE($a3, "acc") }...
# machine draft
begins-applying-to = { CAPITALIZE(CASE($a1, "nom")) } начинает накладывать { CASE($a2, "acc") } { $a3 ->
        [his] себе на { CASE($a4, "acc") }
        [her] себе на { CASE($a4, "acc") }
        [its] себе на { CASE($a4, "acc") }
        [their] себе на { CASE($a4, "acc") }
       *[other] на { CASE($a4, "acc") } { $a3 }
    }...
# machine draft
you-begin-applying-to = Вы начинаете накладывать { CASE($a1, "acc") } на { CASE($a3, "acc") } у { $a2 }...
# machine draft
begins-applying-to-your = { CAPITALIZE(CASE($a1, "nom")) } начинает накладывать { CASE($a2, "acc") } вам на { CASE($a3, "acc") }...
# machine draft
you-feel-start-wrapping-something-around-2 = Вы чувствуете, как { CASE($a1, "nom") } начинает что-то наматывать вам на { CASE($a2, "acc") }...
# machine draft
you-begin-applying-to-neck-though-you = Вы начинаете накладывать { CASE($a1, "acc") } на шею у { $a2 }, хотя уже сомневаетесь, хорошая ли это идея...?
# machine draft
you-feel-start-wrapping-something-around = Вы чувствуете, как { CASE($a1, "nom") } мастерски начинает что-то наматывать вам на { CASE($a2, "acc") }...
