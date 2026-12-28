program WindowsConstructs;
{ What Delphi's Windows units write that npas refused (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Smaller
  Constructs"): a constant pointer of a typecast ordinal (MakeIntResource(1)), a field's type named as an earlier
  field, an enumeration's element given by another, and control characters written with a caret. Written for these
  checks. }

type
  LPWSTR = PWideChar;
  MakeIntResourceW = LPWSTR;
  MakeIntResource = MakeIntResourceW;
  HICON = type NativeUInt;
  HWND = type NativeUInt;
  TSite = class
    Name: string;
  end;

  // A field's type named as an earlier field: Delphi's WNDCLASSEX and WINDOWPOS.
  TWndClass = record
    hIcon: HICON;
    hIconSm: HICON;
  end;

  TWindowPos = record
    hwnd: HWND;
    hwndInsertAfter: HWND;
  end;

  // An element given by another element.
  TPriority = (PriorityHigh, PriorityNormal, PriorityLow, PriorityInvalid, PriorityCount = PriorityInvalid);
  TDpiType = (EffectiveDpi = 0, AngularDpi = 1, RawDpi = 2, DefaultDpi = EffectiveDpi);

const
  RT_CURSOR = MakeIntResource(1);
  RT_BITMAP = MakeIntResource(2);
  RT_RCDATA = PChar(10);
  NoResource = PChar(0);
  Backspace = ^H;
  Paste = ^v;
  CutKeys = [^X, ^C];
  NullSite = TSite($FFFFFFFF);

function Classify(Key: Char): string;
begin
  case Key of
    ^H, ^V, ^X, #32..High(Char): Result := 'edit';
    ^M: Result := 'enter';
  else
    Result := 'other';
  end;
end;

var
  W: TWndClass;
  P: TWindowPos;
  Resource: PChar;
  Site, Other: TSite;
begin
  WriteLn('pointers: ', NativeUInt(RT_CURSOR), ' ', NativeUInt(RT_BITMAP), ' ', NativeUInt(RT_RCDATA), ' ', NoResource = nil,
    ' ', RT_CURSOR = MakeIntResource(1), ' ', RT_CURSOR <> RT_BITMAP);
  Resource := RT_RCDATA;
  WriteLn('variable: ', NativeUInt(Resource), ' ', Resource = RT_RCDATA);
  W.hIcon := 3;
  W.hIconSm := 4;
  P.hwnd := 5;
  P.hwndInsertAfter := 6;
  WriteLn('fields: ', W.hIcon + W.hIconSm, ' ', P.hwnd, ' ', P.hwndInsertAfter, ' ', SizeOf(TWndClass), ' ', SizeOf(TWindowPos));
  WriteLn('enumerations: ', Ord(PriorityCount), ' ', Ord(High(TPriority)), ' ', PriorityCount = PriorityInvalid, ' ', Ord(DefaultDpi), ' ', Ord(High(TDpiType)));
  WriteLn('characters: ', Ord(Backspace), ' ', Ord(Paste), ' ', ^X in CutKeys, ' ', ^V in CutKeys);
  Site := NullSite;
  Other := TSite.Create;
  WriteLn('sentinel: ', Site = NullSite, ' ', Other = NullSite, ' ', NativeUInt(Pointer(Site)));
  Other.Free;
  WriteLn('keys: ', Classify(#8), ' ', Classify(#22), ' ', Classify('a'), ' ', Classify(#13), ' ', Classify(#1));
end.

(* Output:
pointers: 1 2 10 TRUE TRUE TRUE
variable: 10 TRUE
fields: 7 5 6 16 16
enumerations: 3 3 TRUE 0 2
characters: 8 22 TRUE FALSE
sentinel: TRUE FALSE 4294967295
keys: edit edit edit enter other
*)
