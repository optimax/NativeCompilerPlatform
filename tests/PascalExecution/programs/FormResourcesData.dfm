object Store: TStore
  OnCreate = StoreCreate
  Height = 240
  Width = 320
  object First: TGadget
    Count = 300
    Title = 'Hello, '#39'world'#39 +
      ' and more'
    Shade = shBlue
    Shades = [shRed, shBlue]
    Enabled = False
    Ratio = 2.500000000000000000
    Big = 5000000000
    Lines.Strings = (
      'one'
      'two')
    Parts = <
      item
        Caption = 'wheel'
        Weight = 4
      end
      item
        Caption = 'axle'
      end>
  end
  object Second: TGadget
    Count = -5
    Title = 'Z'#252'rich'
    Shades = []
    Ratio = -0.125000000000000000
    Big = $FF
    Buddy = First
    OnPing = Ping
  end
end
