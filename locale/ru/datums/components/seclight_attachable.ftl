# BandaStation: code/datums/components/bayonet_attachable.dm
already-has = уже имеется { $a1 }!
# BandaStation: code/datums/components/seclight_attachable.dm
attached = прикрепление { CASE($a1, "gen") }
# BandaStation: code/datums/components/bayonet_attachable.dm
unscrewed = отвинчивание { CASE($a1, "gen") }
# machine draft
it-has = Это { $a1 } { $a2 }.
# BandaStation: code/datums/components/seclight_attachable.dm
mounted-on-it-with-a-few-screws = держится на нескольких <b>винтах</b>
# BandaStation: code/datums/components/seclight_attachable.dm
permanently-mounted-on-it = не снимается
# BandaStation: code/datums/components/seclight_attachable.dm
it-has-a-mounting-point-for-a = Имеется крепление для <b>фонарика</b>.
# machine draft
toggled = { $a1 }: { $a2 ->
        [on] включено
       *[off] выключено
    }
