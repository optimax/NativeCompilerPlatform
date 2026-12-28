program GivenManagedResults;
{ A statement's custom managed record results begun when it starts and ended when it ends, as dcc64 37.0 begins and ends
  them (TO-DO-PAS "Native Pascal: A Statement's Custom Managed Record Results Initialized When It Starts, as dcc64";
  Documents/architecture/strings-and-lifetime-v1-draft.md, section 9): each call's temporary initialized when the statement
  starts, in the order of its calls, a call a short-circuit skips or an exception stops included, and finalized when it
  ends, the last first; a local variable given to the call itself, any other place assigned from the temporary (Assign),
  the call made before the place's calls are; a value of another type converted by Implicit and Exit's value through a
  temporary and Assign; an if's, a loop's condition's each time it is evaluated, a case selector's over the whole case
  statement; a static array's result never its target itself; WriteLn's arguments one statement; a with statement's
  record held until it ends; Result := F(...) giving the call the function's own storage, but where the call reads
  Result; a generic method's result of T at the record. Every line is dcc64 37.0's output. A value parameter assigned a call is
  ValueParameterGivenResults'. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TR = record
    V: Integer;
    class operator Initialize(out Dest: TR);
    class operator Finalize(var Dest: TR);
    class operator Assign(var Dest: TR; const [ref] Src: TR);
    class operator Implicit(N: Integer): TR;
    class operator Add(const A, B: TR): TR;
    class operator Negative(const A: TR): TR;
  end;

  TS = record
    V: Integer;
    S: string;
    D: Double;
    class operator Initialize(out Dest: TS);
    class operator Finalize(var Dest: TS);
  end;

  TC = record
    N: Integer;
    class operator Finalize(var Dest: TC);
  end;

  TD = record
    N: Integer;
    class operator Finalize(var Dest: TD);
  end;

  TArr = array[0..2] of TR;

  TMakeFn = reference to function(N: Integer): TR;
  TMakeOf = function(N: Integer): TR of object;

  IMaker = interface
    ['{5D2C7F3B-2222-4333-8444-A55566667777}']
    function Make(N: Integer): TR;
  end;

  TMaker = class(TInterfacedObject, IMaker)
    function Make(N: Integer): TR; virtual;
  end;

  THolder = record
    F: Integer;
    function GetItem: TR;
    property Item: TR read GetItem;
  end;

  TEnum = record
    I: Integer;
    function MoveNext: Boolean;
    function GetCurrent: TR;
    property Current: TR read GetCurrent;
  end;

  TRange = record
    function GetEnumerator: TEnum;
  end;

  TU = class
    class function Call<T>(const F: TFunc<T>): T;
    class function Same<T>(const X: T): T;
  end;

var
  Serial, G: Integer;
  Log: string;
  GR: TR;
  Arr: array[0..3] of TR;
  SArr: array[0..3] of TS;

procedure Note(const S: string);
begin
  if Log <> '' then
    Log := Log + ' ';
  Log := Log + S;
end;

procedure Show(const Title: string);
begin
  WriteLn(Title, ': ', Log);
  Log := '';
end;

class operator TR.Initialize(out Dest: TR);
begin
  Inc(Serial);
  Dest.V := Serial * 10;
  Note('I' + IntToStr(Dest.V));
end;

class operator TR.Finalize(var Dest: TR);
begin
  Note('F' + IntToStr(Dest.V));
end;

class operator TR.Assign(var Dest: TR; const [ref] Src: TR);
begin
  Note('A' + IntToStr(Dest.V) + '<' + IntToStr(Src.V));
  Dest.V := Src.V;
end;

class operator TR.Implicit(N: Integer): TR;
begin
  Note('Imp' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
end;

class operator TR.Add(const A, B: TR): TR;
begin
  Note('Add' + IntToStr(A.V) + '+' + IntToStr(B.V) + ':' + IntToStr(Result.V));
  Result.V := A.V + B.V;
end;

class operator TR.Negative(const A: TR): TR;
begin
  Note('Neg' + IntToStr(A.V) + ':' + IntToStr(Result.V));
  Result.V := -A.V;
end;

class operator TS.Initialize(out Dest: TS);
begin
  Inc(Serial);
  Dest.V := Serial * 10;
  Note('SI' + IntToStr(Dest.V));
end;

class operator TS.Finalize(var Dest: TS);
begin
  Note('SF' + IntToStr(Dest.V));
end;

class operator TC.Finalize(var Dest: TC);
begin
  Note('~c');
end;

class operator TD.Finalize(var Dest: TD);
begin
  Note('~d');
end;

function MakeR(N: Integer): TR;
begin
  Note('MakeR' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
  G := G + 100;
end;

function MakeS(N: Integer): TS;
begin
  Note('MakeS' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
end;

function MakeC: TC;
begin
  Note('MakeC');
  Result.N := 1;
end;

function MakeD: TD;
begin
  Note('MakeD');
  Result.N := 2;
end;

function Fail(N: Integer): TR;
begin
  Note('Fail' + IntToStr(N));
  raise Exception.Create('failed');
end;

function Index(N: Integer): Integer;
begin
  Note('Index' + IntToStr(N));
  Result := N;
end;

function Sum(const A, B: TR): Integer;
begin
  Result := A.V + B.V;
end;

function Three(const A, B, C: TR): Integer;
begin
  Result := A.V + B.V + C.V;
end;

procedure ShowCD(const C: TC; const D: TD);
begin
  Note('ShowCD');
end;

procedure TakeR(const A: TR; N: Integer);
begin
  Note('TakeR' + IntToStr(A.V) + ',' + IntToStr(N));
end;

function MakeArr(N: Integer): TArr;
begin
  Note('MakeArr' + IntToStr(N) + ':' + IntToStr(Result[0].V));
  Result[0].V := Result[0].V + N;
end;

function ArrThrough(N: Integer): TArr;
begin
  Result := MakeArr(N + 1);
  Note('back');
end;

function TMaker.Make(N: Integer): TR;
begin
  Note('Make' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
end;

function THolder.GetItem: TR;
begin
  Note('Get:' + IntToStr(Result.V));
end;

function TEnum.MoveNext: Boolean;
begin
  Inc(I);
  Result := I <= 2;
end;

function TEnum.GetCurrent: TR;
begin
  Note('Cur' + IntToStr(I) + ':' + IntToStr(Result.V));
  Result.V := Result.V + I;
end;

function TRange.GetEnumerator: TEnum;
begin
  Result.I := 0;
end;

function ResImplicit: TR;
begin
  Result := 7;
  Note('back');
end;

function ResAdd(const A: TR): TR;
begin
  Result := A + A;
  Note('back');
end;

function ExitCall(N: Integer): TR;
begin
  if N > 0 then
    Exit(MakeR(N));
  Note('none');
end;

function ExitImplicit(N: Integer): TR;
begin
  if N > 0 then
    Exit(N);
  Note('none');
end;

function MakeFn: TMakeFn;
begin
  Result := function(N: Integer): TR
    begin
      Note('Fn' + IntToStr(N) + ':' + IntToStr(Result.V));
    end;
end;

function Through(N: Integer): TR;
begin
  Result := MakeR(N + 1);
  Note('back');
end;

function ThroughSelf(N: Integer): TR;
begin
  Result.V := N;
  Result := MakeR(Result.V);
  Note('back');
end;

class function TU.Call<T>(const F: TFunc<T>): T;
begin
  Result := F();
  Note('called');
end;

class function TU.Same<T>(const X: T): T;
begin
  Result := X;
  Note('same');
end;

procedure Orders;
var
  N, I: Integer;
  R: TR;
begin
  Show('orders');
  N := Sum(MakeR(1), MakeR(2));
  Show('Sum ' + IntToStr(N));
  N := MakeR(1).V + MakeR(2).V;
  Show('plus ' + IntToStr(N));
  if Sum(MakeR(1), MakeR(2)) > 0 then
    Show('if then');
  Show('if after');
  if (MakeR(1).V > 0) or (MakeR(2).V > 0) then
    Show('or then');
  Show('or after');
  I := 0;
  while Sum(MakeR(1), MakeR(2)) > I do
  begin
    Show('while body');
    I := 100000;
  end;
  Show('while after');
  for I := 1 to 2 do
    N := Sum(MakeR(I), MakeR(I + 10));
  Show('for');
  N := Three(MakeR(1), MakeR(2), MakeR(3));
  Show('Three ' + IntToStr(N));
  N := Sum(MakeR(1), MakeR(2)) + Sum(MakeR(3), MakeR(4));
  Show('two sums ' + IntToStr(N));
  try
    N := Sum(MakeR(1), Fail(2));
  except
    on E: Exception do
      Show('raised ' + E.ClassName + ': ' + E.Message);
  end;
  Show('after raise');
  R := MakeR(5);
  Show('assigned ' + IntToStr(R.V));
  WriteLn(MakeR(7).V, ' ', MakeR(8).V);
  Show('WriteLn');
  case Sum(MakeR(1), MakeR(2)) of
    0: Show('case 0');
  else
    Show('case else');
  end;
  Show('case after');
end;

procedure Places;
var
  N: Integer;
  R: TR;
begin
  Show('places');
  G := 1;
  N := G + MakeR(1).V;
  Show('N := G + MakeR(1).V = ' + IntToStr(N));
  N := Sum(MakeR(2), MakeR(3)) + G;
  Show('N := Sum(MakeR(2), MakeR(3)) + G = ' + IntToStr(N));
  Arr[Index(1)] := MakeR(4);
  Show('Arr[Index(1)] := MakeR(4)');
  SArr[Index(2)] := MakeS(5);
  Show('SArr[Index(2)] := MakeS(5)');
  Arr[Index(3)] := R;
  Show('Arr[Index(3)] := R');
  Arr[Index(0)].V := MakeR(6).V;
  Show('Arr[Index(0)].V := MakeR(6).V');
  Arr[Index(2)] := 7;
  Show('Arr[Index(2)] := 7');
  Arr[Index(1)] := MakeR(8) + R;
  Show('Arr[Index(1)] := MakeR(8) + R');
  Arr[Index(3)] := TR(9);
  Show('Arr[Index(3)] := TR(9)');
  GR := MakeR(10);
  Show('GR := MakeR(10)');
  GR := 11;
  Show('GR := 11');
  TakeR(MakeR(12), G);
  Show('TakeR(MakeR(12), G)');
  ShowCD(MakeC, MakeD);
  Show('ShowCD(MakeC, MakeD)');
  R := MakeR(R.V);
  Show('R := MakeR(R.V)');
end;

procedure Values;
var
  R, A: TR;
  Fn: TMakeFn;
  Method: TMakeOf;
  Mk: TMaker;
  Intf: IMaker;
  Holder: THolder;
  Range: TRange;
begin
  Show('values');
  R := 7;
  Show('R := 7');
  R := TR(8);
  Show('R := TR(8)');
  R := A + A;
  Show('R := A + A');
  R := -A;
  Show('R := -A');
  R := ResImplicit;
  Show('R := ResImplicit');
  R := ResAdd(A);
  Show('R := ResAdd(A)');
  Fn := MakeFn();
  R := Fn(1);
  Show('R := Fn(1)');
  Mk := TMaker.Create;
  Intf := Mk;
  R := Mk.Make(2);
  Show('R := Mk.Make(2)');
  Method := Mk.Make;
  R := Method(3);
  Show('R := Method(3)');
  R := Intf.Make(4);
  Show('R := Intf.Make(4)');
  Intf := nil;
  R := Holder.Item;
  Show('R := Holder.Item');
  for R in Range do
    Note('body');
  Show('for R in Range');
  R := ExitCall(5);
  Show('R := ExitCall(5)');
  R := ExitCall(0);
  Show('R := ExitCall(0)');
  R := ExitImplicit(6);
  Show('R := ExitImplicit(6)');
  begin
    var V := MakeR(9);
    Show('var V := MakeR(9)');
    var W: TR := 10;
    Show('var W: TR := 10');
    var X: TR := A + A;
    Show('var X: TR := A + A');
  end;
  Show('block end');
  with MakeR(11) do
    Note('with ' + IntToStr(V));
  Show('with MakeR(11)');
end;

procedure Arrays;
var
  A: TArr;
begin
  Show('arrays');
  A := MakeArr(1);
  Show('A := MakeArr(1)');
  A := ArrThrough(2);
  Show('A := ArrThrough(2)');
  MakeArr(4);
  Show('MakeArr(4);');
end;

procedure Loops;
var
  N: Integer;
begin
  Show('loops');
  while MakeR(1).V < 0 do
    Note('never');
  Show('while');
  repeat
    Note('body');
  until MakeR(2).V > 0;
  Show('repeat');
  for N := 1 to 2 do
  begin
    case MakeR(N).V mod 2 of
      0: Break;
    else
      Note('odd');
    end;
    Note('after case');
  end;
  Show('for case break');
  WriteLn(MakeR(3).V + G, ' ', Sum(MakeR(4), MakeR(5)));
  Show('WriteLn');
end;

procedure Results;
var
  R, S: TR;
begin
  Show('results');
  R := Through(1);
  Show('R := Through(1)');
  R := ThroughSelf(2);
  Show('R := ThroughSelf(2)');
  R := TU.Call<TR>(function: TR
    begin
      Note('fn:' + IntToStr(Result.V));
      Result.V := Result.V + 3;
    end);
  Show('R := TU.Call<TR>(fn)');
  S := TU.Same<TR>(R);
  Show('S := TU.Same<TR>(R)');
  TU.Same<TR>(MakeR(4));
  Show('TU.Same<TR>(MakeR(4));');
end;

begin
  try
    Orders;
    Places;
    Values;
    Arrays;
    Loops;
    Results;
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  Show('end');
end.

(* Output:
orders: I10 I20 I30 I40 I50 SI60 SI70 SI80 SI90 I100
Sum 233: I110 I120 MakeR1:110 MakeR2:120 F122 F111
plus 273: I130 I140 MakeR1:130 MakeR2:140 F142 F131
if then: I150 I160 MakeR1:150 MakeR2:160 F162 F151
if after: 
or then: I170 I180 MakeR1:170 F180 F171
or after: 
while body: I190 I200 MakeR1:190 MakeR2:200 F202 F191
while after: I210 I220 MakeR1:210 MakeR2:220 F222 F211
for: I230 I240 MakeR1:230 MakeR11:240 F251 F231 I250 I260 MakeR2:250 MakeR12:260 F272 F252
Three 846: I270 I280 I290 MakeR1:270 MakeR2:280 MakeR3:290 F293 F282 F271
two sums 1270: I300 I310 I320 I330 MakeR1:300 MakeR2:310 MakeR3:320 MakeR4:330 F334 F323 F312 F301
raised Exception: failed: I340 I350 MakeR1:340 Fail2 F350 F341
after raise: 
assigned 105: MakeR5:100
367 378
WriteLn: I360 I370 MakeR7:360 MakeR8:370 F378 F367
case else: I380 I390 MakeR1:380 MakeR2:390
case after: F392 F381
places: F105 I400
N := G + MakeR(1).V = 512: I410 MakeR1:410 F411
N := Sum(MakeR(2), MakeR(3)) + G = 1156: I420 I430 MakeR2:420 MakeR3:430 F433 F422
Arr[Index(1)] := MakeR(4): I440 MakeR4:440 Index1 A30<444 F444
SArr[Index(2)] := MakeS(5): SI450 MakeS5:450 Index2 SF455
Arr[Index(3)] := R: Index3 A50<400
Arr[Index(0)].V := MakeR(6).V: I460 MakeR6:460 Index0 F466
Arr[Index(2)] := 7: I470 Index2 Imp7:470 A40<477 F477
Arr[Index(1)] := MakeR(8) + R: I480 I490 MakeR8:480 Add488+400:490 Index1 A444<888 F888 F488
Arr[Index(3)] := TR(9): I500 Imp9:500 Index3 A400<509 F509
GR := MakeR(10): I510 MakeR10:510 A10<520 F520
GR := 11: I520 Imp11:520 A520<531 F531
TakeR(MakeR(12), G): I530 MakeR12:530 TakeR542,801 F542
ShowCD(MakeC, MakeD): MakeC MakeD ShowCD ~d ~c
R := MakeR(R.V): I540 MakeR400:540 A400<940 F940
values: F940 I550 I560
R := 7: I570 Imp7:570 A550<577 F577
R := TR(8): Imp8:577
R := A + A: Add560+560:585
R := -A: Neg560:1120
R := ResImplicit: I580 Imp7:580 A-560<587 F587 back
R := ResAdd(A): Add560+560:587 back
R := Fn(1): Fn1:1120
R := Mk.Make(2): Make2:1120
R := Method(3): Make3:1122
R := Intf.Make(4): Make4:1125
R := Holder.Item: Get:1129
for R in Range: Cur1:1129 body Cur2:1130 body
R := ExitCall(5): I590 MakeR5:590 A1132<595 F595
R := ExitCall(0): none
R := ExitImplicit(6): I600 Imp6:600 A595<606 F606
var V := MakeR(9): I610 MakeR9:610
var W: TR := 10: I620 I630 Imp10:630 A620<640 F640
var X: TR := A + A: I640 Add560+560:640
block end: F1120 F640 F619
with MakeR(11): I650 MakeR11:650 with 661 F661
arrays: F560 F606 I660 I670 I680
A := MakeArr(1): I690 I700 I710 MakeArr1:690 A660<691 A670<700 A680<710 F691 F700 F710
A := ArrThrough(2): I720 I730 I740 I750 I760 I770 MakeArr3:750 A720<753 A730<760 A740<770 F753 F760 F770 back A691<753 A700<760 A710<770 F753 F760 F770
MakeArr(4);: I780 I790 I800 MakeArr4:780 F784 F790 F800
loops: F753 F760 F770
while: I810 MakeR1:810 F811
repeat: body I820 MakeR2:820 F822
for case break: I830 MakeR1:830 odd F831 after case I840 MakeR2:840 F842
2554 1739
WriteLn: I850 I860 I870 MakeR3:850 MakeR4:860 MakeR5:870 F875 F864 F853
results: I880 I890
R := Through(1): MakeR2:880 back
R := ThroughSelf(2): I900 MakeR2:900 A2<902 F902 back
R := TU.Call<TR>(fn): fn:902 called
S := TU.Same<TR>(R): A890<905 same
TU.Same<TR>(MakeR(4));: I910 I920 MakeR4:910 A920<914 same F914 F914
end: F905 F905
*)
