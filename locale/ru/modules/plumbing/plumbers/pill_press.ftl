# machine draft
chemical-press = химический пресс
    .gen = химического пресса
    .dat = химическому прессу
    .acc = химический пресс
    .ins = химическим прессом
    .pre = химическом прессе
    .gender = male
# machine draft
a-press-that-makes-pills-patches-and = Пресс, изготавливающий таблетки, пластыри и бутылки.
# machine draft
text = { $a2 ->
        [pill] таблетка
        [patch] пластырь
       *[bottle] бутылка
    } «{ $a1 }»
    .gen = { $a2 ->
        [pill] таблетки
        [patch] пластыря
       *[bottle] бутылки
    } «{ $a1 }»
    .dat = { $a2 ->
        [pill] таблетке
        [patch] пластырю
       *[bottle] бутылке
    } «{ $a1 }»
    .acc = { $a2 ->
        [pill] таблетку
        [patch] пластырь
       *[bottle] бутылку
    } «{ $a1 }»
    .ins = { $a2 ->
        [pill] таблеткой
        [patch] пластырем
       *[bottle] бутылкой
    } «{ $a1 }»
    .pre = { $a2 ->
        [pill] таблетке
        [patch] пластыре
       *[bottle] бутылке
    } «{ $a1 }»
    .gender = { $a2 ->
        [patch] male
       *[other] female
    }
