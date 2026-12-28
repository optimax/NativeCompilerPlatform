  { Records whose Delphi form the metadata's struct does not give (written for Native Pascal, in the generated type
    section so that its pointers may name them): WM_NCCALCSIZE's parameters, whose three rectangles Delphi also names one
    by one. }
  TNCCalcSizeParams = record
    case Integer of
      0: (rgrc: array[0..2] of TRect; lppos: PWindowPos);
      1: (rgrc0: TRect; rgrc1: TRect; rgrc2: TRect);
  end;
  NCCALCSIZE_PARAMS = TNCCalcSizeParams;
