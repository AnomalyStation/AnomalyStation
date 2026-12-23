# machine draft
cant-be-made-any-faster = { CAPITALIZE(CASE($a1, "nom")) } нельзя сделать быстрее!
# machine draft
you-gently-let-go-of = Вы осторожно отпускаете { CASE($a1, "acc") }.
# machine draft
cant-get-a-grip-on-because-hands = { CAPITALIZE(CASE($a1, "nom")) } не может ухватиться за { CASE($a2, "acc") }: руки заняты!
# machine draft
you-cant-get-a-grip-on-because = Вы не можете ухватиться за { CASE($a1, "acc") }: ваши руки заняты!
# machine draft
cant-get-footing-on = { CAPITALIZE(CASE($a1, "nom")) } не может найти опору на { CASE($a3, "pre") }!
# machine draft
you-cant-get-your-footing-on = Вы не можете найти опору на { CASE($a1, "pre") }!
# machine draft
has-already-been-coated-with-red-thats = { CAPITALIZE(CASE($a1, "nom")) } уже покрыт{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    } красным, быстрее не поедет!
# machine draft
its-too-dangerous-to-smear-on-while = Мазать { CASE($a1, "acc") } на { CASE($a2, "acc") }, пока на этом кто-то едет, слишком опасно!
