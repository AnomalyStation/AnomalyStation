# machine draft
s-wireless-port-has-been = Беспроводной порт { CASE($a1, "gen") } был { $a2 ->
        [disabled] отключён
       *[enabled] включён
    }!
# machine draft
your-subspace-transceiver-has-been = Ваш субпространственный трансивер { $a1 ->
        [enabled] включён
       *[disabled] отключён
    }!
# machine draft
your-system-files-are-being-wiped = ВАШИ СИСТЕМНЫЕ ФАЙЛЫ СТИРАЮТСЯ!
# machine draft
is-trying-to-upload-self-into-thats = { CAPITALIZE(CASE($a1, "nom")) } пытается загрузить себя в { CASE($a3, "acc") }! Ничем хорошим это не кончится!
# machine draft
are-you-sure-you-want-to-wipe = Вы уверены, что хотите стереть память этой карты?
# machine draft
text = { CASE($a1, "nom") } - { $a2 }
    .gen = { CASE($a1, "gen") } - { $a2 }
    .dat = { CASE($a1, "dat") } - { $a2 }
    .acc = { CASE($a1, "acc") } - { $a2 }
    .ins = { CASE($a1, "ins") } - { $a2 }
    .pre = { CASE($a1, "pre") } - { $a2 }
    .gender = { GENDER($a1) }
