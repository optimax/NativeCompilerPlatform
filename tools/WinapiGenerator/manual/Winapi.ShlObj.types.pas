  { Delphi's enumerated type DEVICE_SCALE_FACTOR, of four bytes, which the metadata gives as an integer with constants, so
    that a member is named by its type too (DEVICE_SCALE_FACTOR.SCALE_500_PERCENT) and an integer is no value of it
    (TO-DO-PAS "Native Pascal: TCharHelper's Class Functions of a String and a UCS4Char, and Winapi.ShlObj's
    DEVICE_SCALE_FACTOR, as Delphi's"). }
  {$MINENUMSIZE 4}
  DEVICE_SCALE_FACTOR = (DEVICE_SCALE_FACTOR_INVALID = 0, SCALE_100_PERCENT = 100, SCALE_120_PERCENT = 120,
    SCALE_125_PERCENT = 125, SCALE_140_PERCENT = 140, SCALE_150_PERCENT = 150, SCALE_160_PERCENT = 160,
    SCALE_175_PERCENT = 175, SCALE_180_PERCENT = 180, SCALE_200_PERCENT = 200, SCALE_225_PERCENT = 225,
    SCALE_250_PERCENT = 250, SCALE_300_PERCENT = 300, SCALE_350_PERCENT = 350, SCALE_400_PERCENT = 400,
    SCALE_450_PERCENT = 450, SCALE_500_PERCENT = 500);
  {$MINENUMSIZE 1}
