# machine draft
you-are-a-agent = Вы — агент { $a1 ->
         [syndicate] Синдиката
        *[other] { CASE($a1, "gen") }
    }!
# BandaStation: code/modules/antagonists/nukeop/datums/operative.dm
the-nuclear-authorization-code-is = Код ядерной аутентификации: <B>{ $a1 }</B>
# machine draft
no-valid-nuke-found = Подходящая боеголовка не найдена!
