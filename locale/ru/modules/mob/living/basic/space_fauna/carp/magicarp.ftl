# machine draft
text = { $a1 ->
        [dancing] танцующий
        [arcane] чародейский
        [babbling] бормочущий
        [transforming] превращающий
        [grim] мрачный
        [unbarred] отпирающий
        [blazing] пылающий
        [frigid] морозный
        [weightless] невесомый
        [vital] животворный
        [vorpal] ворпальный
        [quantum] квантовый
        [warping] искажающий
       *[other] { $a1 }
    } { $a2 }
    .gen = { $a1 ->
        [dancing] танцующего
        [arcane] чародейского
        [babbling] бормочущего
        [transforming] превращающего
        [grim] мрачного
        [unbarred] отпирающего
        [blazing] пылающего
        [frigid] морозного
        [weightless] невесомого
        [vital] животворного
        [vorpal] ворпального
        [quantum] квантового
        [warping] искажающего
       *[other] { $a1 }
    } { CASE($a2, "gen") }
    .dat = { $a1 ->
        [dancing] танцующему
        [arcane] чародейскому
        [babbling] бормочущему
        [transforming] превращающему
        [grim] мрачному
        [unbarred] отпирающему
        [blazing] пылающему
        [frigid] морозному
        [weightless] невесомому
        [vital] животворному
        [vorpal] ворпальному
        [quantum] квантовому
        [warping] искажающему
       *[other] { $a1 }
    } { CASE($a2, "dat") }
    .acc = { $a1 ->
        [dancing] танцующего
        [arcane] чародейского
        [babbling] бормочущего
        [transforming] превращающего
        [grim] мрачного
        [unbarred] отпирающего
        [blazing] пылающего
        [frigid] морозного
        [weightless] невесомого
        [vital] животворного
        [vorpal] ворпального
        [quantum] квантового
        [warping] искажающего
       *[other] { $a1 }
    } { CASE($a2, "acc") }
    .ins = { $a1 ->
        [dancing] танцующим
        [arcane] чародейским
        [babbling] бормочущим
        [transforming] превращающим
        [grim] мрачным
        [unbarred] отпирающим
        [blazing] пылающим
        [frigid] морозным
        [weightless] невесомым
        [vital] животворным
        [vorpal] ворпальным
        [quantum] квантовым
        [warping] искажающим
       *[other] { $a1 }
    } { CASE($a2, "ins") }
    .pre = { $a1 ->
        [dancing] танцующем
        [arcane] чародейском
        [babbling] бормочущем
        [transforming] превращающем
        [grim] мрачном
        [unbarred] отпирающем
        [blazing] пылающем
        [frigid] морозном
        [weightless] невесомом
        [vital] животворном
        [vorpal] ворпальном
        [quantum] квантовом
        [warping] искажающем
       *[other] { $a1 }
    } { CASE($a2, "pre") }
    .gender = male
