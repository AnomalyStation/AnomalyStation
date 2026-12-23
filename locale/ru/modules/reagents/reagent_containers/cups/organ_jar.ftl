# machine draft
any-organ-inside-the-jar-will-be = Любой орган внутри банки будет сохранён, если она полностью заполнена формальдегидом.
# machine draft
the-brain-is-twitching = Мозг подёргивается...
# machine draft
you-can-see-a-note-attached-to = <i>Вы видите записку, прикреплённую снизу..</i>
# machine draft
according-to-the-note-this-jar-mustve = Судя по записке, эта банка должна была застрять на почте минимум на 50 лет...
# machine draft
it-reads = Там написано...
# machine draft
greetings-xxx-i-stumbled-upon-a-hermit = Приветствую, XXX. В путешествиях я наткнулся на отшельника, чьи странности сразу заинтересовали меня. Уверен, его мозг будет так же полезен вашим исследованиям, как моим. Подпись: YYY.
# machine draft
hey-xxx-management-wanted-me-to-discard = Эй, XXX. Руководство хотело, чтобы я выбросил мозг этого бедолаги, заявив, что он «слишком повреждён для восстановления», так что я решил подкинуть вам косточку. Знаю, вам такое нравится. Подпись: ZZZ.
# machine draft
in-a-jar = { $a1 } в банке
    .gen = { CASE($a1, "gen") } в банке
    .dat = { CASE($a1, "dat") } в банке
    .acc = { CASE($a1, "acc") } в банке
    .ins = { CASE($a1, "ins") } в банке
    .pre = { CASE($a1, "pre") } в банке
    .gender = { GENDER($a1) }
# machine draft
a-jar-with-inside-it = Банка, а внутри неё — { $a1 }.
# machine draft
brain-in-a-jar = мозг в банке
    .gen = мозга в банке
    .dat = мозгу в банке
    .acc = мозг в банке
    .ins = мозгом в банке
    .pre = мозге в банке
    .gender = male
# machine draft
a-brain-in-a-jar-you-can = Мозг в банке. Видно, как он подёргивается...
# machine draft
inserted = вставлено { $a1 }
# BandaStation: code/game/objects/items/devices/vaporizer.dm
removed = батарея извлечена
# machine draft
the-jar-already-contains = в банке уже есть { CASE($a1, "nom") }
