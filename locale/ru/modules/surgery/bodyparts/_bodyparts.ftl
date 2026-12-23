# machine draft
this-limb-has-bruising = На этой конечности { $a1 ->
        [severe] сильные
       *[minor] лёгкие
    } ушибы.
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
severe = тяжёлые
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
minor = лёгкие
# machine draft
this-limb-has-burns = На этой конечности { $a1 ->
        [severe] сильные
       *[minor] лёгкие
    } ожоги.
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
no-damage = ноль повреждений
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
brute-damage-and-burn-damage = { $a1 } урона от ушибов и { $a2 } урона от ожогов
# BandaStation: code/__HELPERS/_lists.dm
and = {" "}и{" "}
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
ok = невредимой
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
is-disabled = {" "}обездвижена
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
but-otherwise = , но в целом
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
and-2 = {" "}и
# machine draft
your = <span class='{ $a1 }'>Ваша { CASE($a2, "nom") }{ $a3 }{ $a4 }{ $a5 }.</span>
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
has = {" "}имеет{" "}
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
looks = {" "}выглядит{" "}
# machine draft
text = {"\u0009"}{ $a1 }
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
stuck-to = застревает у вас на
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
embedded-in = впивается у вас в
# machine draft
there-is-your = {"\u0009"}<a href='byond://?src={ $a1 };embedded_object={ $a2 };embedded_limb={ $a3 }'>{ $a4 } { CAPITALIZE(CASE($a5, "nom")) } { $a6 } { CASE($a7, "acc") }!</a>
# machine draft
text-2 = <a href='byond://?src={ $a1 };remove_tourniquet={ $a2 }'>{ $a3 } { CASE($a4, "acc") }</a>
# machine draft
there-is-tightly-secured-around = {"\u0009"}Вокруг { CASE($a2, "gen") } плотно закреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { $a1 }
# machine draft
your-neck = вашу шею!
# machine draft
it = это.
# machine draft
text-3 = <a href='byond://?src={ $a1 };gauze_limb={ $a2 }'>{ $a3 } { CASE($a4, "acc") }</a>
# machine draft
there-is-wrapped-around-your = {"\u0009"}{ CAPITALIZE(CASE($a1, "nom")) } обёрнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } вокруг { CASE($a2, "gen") }.
# machine draft
its-lightly-bleeding = Оно слегка кровоточит.
# machine draft
its-bleeding = Оно кровоточит.
# machine draft
its-bleeding-heavily = Оно сильно кровоточит!
# machine draft
its-bleeding-profusely = Сильно кровоточит!
# machine draft
you-are-loosing-blood-you-should-wrap = Вы теряете кровь. Обмотайте конечность марлей или зажмите её рукой (целясь в конечность), чтобы остановить кровотечение.
# machine draft
skin-has-been-incised = кожа надрезана
# machine draft
skin-is-opened = кожа вскрыта
# machine draft
blood-vessels-are-unclamped-and-bleeding = кровеносные сосуды не зажаты и кровоточат
# machine draft
blood-vessels-are-clamped-shut = кровеносные сосуды зажаты
# machine draft
organs-have-been-incised = органы вскрыты
# machine draft
bones-have-been-sawed-apart = кости распилены
# machine draft
bones-have-been-drilled-through = кости были просверлены насквозь
# machine draft
prosthetic-item-is-unsecured = протез не закреплён
# machine draft
got-a-layer-of-plastic-applied-to = на него нанесён слой пластика
# machine draft
chest-cavity-is-wide-open = грудная клетка широко раскрыта
# machine draft
your-limb-is-undergoing-surgery-if-no = Вашу конечность оперируют. Если врачей нет рядом, вы можете зашить или прижечь себя, чтобы отменить операцию.
# machine draft
its = Это { $a1 }!
# machine draft
the-skin-on-has-been-incised = Кожа на { CASE($a1, "pre") } надрезана.
# machine draft
the-skin-on-is-opened = Кожа на { CASE($a1, "pre") } вскрыта.
# machine draft
blood-vessels-are-unclamped = кровеносные сосуды не зажаты{ $a1 }
# machine draft
and-bleeding = {" "}и кровоточат
# machine draft
the-blood-vessels-in-are-unclamped = Кровеносные сосуды в { CASE($a1, "pre") } разжаты{ $a2 }
# machine draft
and-bleeding-2 = {" "}и кровоточит!
# machine draft
the-blood-vessels-in-are-clamped-shut = Кровеносные сосуды в { CASE($a1, "pre") } зажаты.
# machine draft
the-organs-within-have-been-incised = органы внутри были рассечены
# machine draft
the-organs-in-have-been-incised = Органы { CASE($a1, "gen") } рассечены.
# machine draft
the-bones-within-have-been-sawed-apart = кости внутри были распилены
# machine draft
the-bones-in-have-been-sawed-apart = Кости в { CASE($a1, "pre") } распилены.
# machine draft
the-bones-within-have-been-drilled-throu = кости внутри просверлены насквозь
# machine draft
the-bones-in-have-been-drilled-through = Кости в { CASE($a1, "pre") } просверлены насквозь.
# machine draft
is-unsecured-and-loose = { CAPITALIZE(CASE($a1, "nom")) } не закреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } и болтается!
# machine draft
a-layer-of-plastic-has-been-applied = На { CASE($a1, "acc") } нанесён слой пластика.
# machine draft
the-chest-cavity-is-wide-open = грудная клетка широко раскрыта
# machine draft
chest-cavity-is-wide-open-2 = { $a1 ->
        [The] Грудная клетка
       *[other] { CAPITALIZE(WORD($a1)) } грудная клетка
    } широко раскрыта!
# machine draft
s = { CASE($a1, "gen") } { $a2 }.
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
s-body-rejects = Тело { CASE($a1, "gen") } отвергает { CASE($a2, "acc") }!
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
jams-into-empty-socket = { CAPITALIZE(CASE($a1, "nom")) } вклинивает { CASE($a2, "acc") } в пустой сокет на своём теле!
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
you-force-into-your-empty-socket-and = Вы вставляете { CASE($a1, "gen") } в свой пустой сокет, и { $a1 } встаёт на место!
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
jams-into-s-empty-socket = { CAPITALIZE(CASE($a1, "nom")) } вклинивает { CASE($a2, "acc") } в пустой сокет на теле { CASE($a3, "gen") }!
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
forces-into-your-empty-socket-and-it = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "gen") } в свой пустой сокет, и { $a2 } встаёт на место!
# machine draft
you-could-perform-on-with = Вы могли бы выполнить { CASE($a1, "acc") } на { CASE($a2, "pre") } с помощью { CASE($a3, "gen") }...
# machine draft
s-seems-to-malfunction = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } вроде бы сбоит!
# machine draft
limb = конечность
    .gen = конечности
    .dat = конечности
    .acc = конечность
    .ins = конечностью
    .pre = конечности
    .gender = female
# machine draft
why-is-it-detached = Почему она отделена?..
# machine draft
text-4 = { $a2 } ({ $a1 })
    .gen = { CASE($a2, "gen") } ({ $a1 })
    .dat = { CASE($a2, "dat") } ({ $a1 })
    .acc = { CASE($a2, "acc") } ({ $a1 })
    .ins = { CASE($a2, "ins") } ({ $a1 })
    .pre = { CASE($a2, "pre") } ({ $a1 })
    .gender = { GENDER($a2) }
