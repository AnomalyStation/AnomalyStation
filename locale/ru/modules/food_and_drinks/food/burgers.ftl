# machine draft
oh-ye-gods-is-ruined-but-what = О боги! { CAPITALIZE(CASE($a1, "nom")) } испорчен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }! Но что если...?
# machine draft
rattles-a-length-of-chain = { CAPITALIZE(CASE($a1, "nom")) } гремит куском цепи.
# machine draft
spews-out-a-glob-of-ectoplasm = { CAPITALIZE(CASE($a1, "nom")) } выплёвывает комок эктоплазмы!
# machine draft
starts-to-eat-in-one-bite-it = { CAPITALIZE(CASE($a1, "nom")) } начинает есть { CASE($a2, "acc") } в один укус, похоже на попытку самоубийства!
# machine draft
steamed-ham = ветчина на пару
    .gen = ветчины на пару
    .dat = ветчине на пару
    .acc = ветчину на пару
    .ins = ветчиной на пару
    .pre = ветчине на пару
    .gender = female
# machine draft
burger = бургер «{ $a1 }»
    .gen = бургера «{ $a1 }»
    .dat = бургеру «{ $a1 }»
    .acc = бургер «{ $a1 }»
    .ins = бургером «{ $a1 }»
    .pre = бургере «{ $a1 }»
    .gender = male
# machine draft
ooooooo = ОоОоОоо.
# machine draft
ooooooooooo = ОоооООооОоо!!
