# machine draft
there-is-a-hole-in-this = в { CASE($a1, "pre") } есть дыра!
# machine draft
pulling-out = вытаскивание { CASE($a1, "gen") }...
# machine draft
that-apple-was-wormy = Это яблоко было червивым!
# machine draft
its-a-little-piece-of-eden-serpent = Это маленький кусочек Эдема. Змей в комплект не входит, вместо него червяк.
# machine draft
its-a-little-piece-of-eden-the = Это маленький кусочек Эдема. { $a1 ->
        [serpent] Змей пропал
        [worm] Червяк пропал
       *[other] Кое-что пропало
    }.
# machine draft
slice = Нарезать
