program ValueParameterGivenResults;
{ A value parameter of a custom managed record assigned a call of a function of its type, as dcc64 37.0 gives it (TO-DO-PAS
  "Native Pascal: A Value Parameter Assigned a Call, Given to the Call as dcc64 Gives It";
  Documents/architecture/strings-and-lifetime-v1-draft.md, section 9.3): the routine's own copy (Initialize, then Assign,
  when it starts; Finalize when it ends) given to the call itself, no temporary and no Assign, as a local variable is: a
  function's, a record's method, an inline routine's, a call through an interface, a virtual method, a procedural value,
  a method pointer and a property's reader, a class operator's and an explicit typecast's, in a loop, before an Exit, a
  record holding one and a larger record holding one and a string, a generic method's parameter of T at the record and at
  a record holding it, and a function that raises after writing it. Through a temporary of the statement and Assign: a
  call whose arguments name the parameter (by value, const and var, a generic method's too), a static array's result, a
  field of the parameter, a value Implicit converts, a record constructor called on the type, and a var or out
  parameter. A const parameter, const [ref] too, assigned is E2064, in dcc64 37.0 and npas alike. Every line is dcc64
  37.0's output. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  PR = ^TR;
  TR = record
    V: Integer;
    constructor Create(N: Integer);
    class operator Initialize(out Dest: TR);
    class operator Finalize(var Dest: TR);
    class operator Assign(var Dest: TR; const [ref] Src: TR);
    class operator Implicit(N: Integer): TR;
    class operator Add(const A, B: TR): TR;
  end;

  THolder = record
    Tag: Integer;
    R: TR;
  end;

  TBig = record
    R: TR;
    S: string;
    D: array[0..5] of Int64;
  end;

  TArr = array[0..1] of TR;

  TMakeFn = function(N: Integer): TR;
  TMakeOf = function(N: Integer): TR of object;

  IMaker = interface
    ['{6E2C7F3B-2222-4333-8444-A55566667779}']
    function Make(N: Integer): TR;
  end;

  TMaker = class(TInterfacedObject, IMaker)
    function Make(N: Integer): TR; virtual;
  end;

  TItems = record
    F: Integer;
    function GetItem: TR;
    property Item: TR read GetItem;
  end;

  TRec = record
    Tag: Integer;
    procedure Take(V: TR);
  end;

  TU = class
    class function Make<T>(const F: TFunc<T>): T;
    class function Same<T>(const X: T): T;
    class function Copied<T>(X: T): T;
    class procedure Put<T>(V: T; const F: TFunc<T>; const Text: TFunc<T, string>);
    class procedure PutNamed<T>(V: T; const Text: TFunc<T, string>);
    class procedure PutCopied<T>(V: T; const Text: TFunc<T, string>);
    class procedure PutDelegate<T>(V: T; const F: TFunc<T>; const Text: TFunc<T, string>);
  end;

var
  Serial: Integer;
  Log: string;
  TheMaker: TMaker;
  Intf: IMaker;
  Items: TItems;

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

constructor TR.Create(N: Integer);
begin
  Note('Create' + IntToStr(N) + ':' + IntToStr(V));
  V := V + N;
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

function MakeR(N: Integer): TR;
begin
  Note('MakeR' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
end;

function SameR(const A: TR): TR;
begin
  Note('SameR' + IntToStr(A.V) + ':' + IntToStr(Result.V));
  Result.V := Result.V + A.V;
end;

function CopyR(A: TR): TR;
begin
  Note('CopyR' + IntToStr(A.V) + ':' + IntToStr(Result.V));
  Result.V := Result.V + A.V;
end;

function TakeVar(var X: TR): TR;
begin
  Note('TakeVar' + IntToStr(X.V) + ':' + IntToStr(Result.V));
  Result.V := Result.V + X.V;
end;

function MakeBad(N: Integer): TR;
begin
  Note('MakeBad' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := N;
  raise Exception.Create('bad' + IntToStr(N));
end;

function MakeHolder(N: Integer): THolder;
begin
  Note('MakeHolder' + IntToStr(N) + ':' + IntToStr(Result.R.V));
  Result.Tag := N;
  Result.R.V := Result.R.V + N;
end;

function MakeBig(N: Integer): TBig;
begin
  Note('MakeBig' + IntToStr(N) + ':' + IntToStr(Result.R.V));
  Result.S := 'b' + IntToStr(N);
  Result.R.V := Result.R.V + N;
end;

function MakeArr(N: Integer): TArr;
begin
  Note('MakeArr' + IntToStr(N) + ':' + IntToStr(Result[0].V) + ',' + IntToStr(Result[1].V));
  Result[0].V := Result[0].V + N;
  Result[1].V := Result[1].V + N;
end;

function TMaker.Make(N: Integer): TR;
begin
  Note('Make' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
end;

function TItems.GetItem: TR;
begin
  Note('Get' + IntToStr(F) + ':' + IntToStr(Result.V));
  Result.V := Result.V + F;
end;

procedure TRec.Take(V: TR);
begin
  V := MakeR(Tag);
  Note('V' + IntToStr(V.V));
end;

class function TU.Make<T>(const F: TFunc<T>): T;
begin
  Result := F();
end;

class function TU.Same<T>(const X: T): T;
begin
  Result := X;
end;

class function TU.Copied<T>(X: T): T;
begin
  Result := X;
end;

class procedure TU.Put<T>(V: T; const F: TFunc<T>; const Text: TFunc<T, string>);
begin
  Note('in' + Text(V));
  V := Make<T>(F);
  Note('V' + Text(V));
end;

class procedure TU.PutNamed<T>(V: T; const Text: TFunc<T, string>);
begin
  Note('in' + Text(V));
  V := Same<T>(V);
  Note('V' + Text(V));
end;

class procedure TU.PutCopied<T>(V: T; const Text: TFunc<T, string>);
begin
  Note('in' + Text(V));
  V := Copied<T>(V);
  Note('V' + Text(V));
end;

class procedure TU.PutDelegate<T>(V: T; const F: TFunc<T>; const Text: TFunc<T, string>);
begin
  V := F();
  Note('V' + Text(V));
end;

procedure ByValue(V: TR);
begin
  Note('in' + IntToStr(V.V));
  V := MakeR(3);
  Note('V' + IntToStr(V.V));
end;

procedure ByValueTwice(V: TR);
begin
  V := MakeR(3);
  V := MakeR(4);
  Note('V' + IntToStr(V.V));
end;

procedure OnlyWritten(V: TR);
begin
  V := MakeR(5);
end;

procedure Inlined(V: TR); inline;
begin
  V := MakeR(1);
  Note('V' + IntToStr(V.V));
end;

procedure AddressTaken(V: TR);
var
  P: PR;
begin
  P := @V;
  V := MakeR(2);
  Note('P' + IntToStr(P^.V));
end;

procedure ThroughInterface(V: TR);
begin
  V := Intf.Make(3);
  Note('V' + IntToStr(V.V));
end;

procedure ThroughVirtual(V: TR);
begin
  V := TheMaker.Make(4);
  Note('V' + IntToStr(V.V));
end;

procedure ThroughPointer(V: TR);
var
  F: TMakeFn;
begin
  F := MakeR;
  V := F(5);
  Note('V' + IntToStr(V.V));
end;

procedure ThroughMethod(V: TR);
var
  F: TMakeOf;
begin
  F := TheMaker.Make;
  V := F(6);
  Note('V' + IntToStr(V.V));
end;

procedure ThroughProperty(V: TR);
begin
  V := Items.Item;
  Note('V' + IntToStr(V.V));
end;

procedure Cast(V: TR);
begin
  V := TR(8);
  Note('V' + IntToStr(V.V));
end;

procedure Added(V: TR; const B: TR);
begin
  V := B + B;
  Note('V' + IntToStr(V.V));
end;

procedure InLoop(V: TR);
var
  I: Integer;
begin
  for I := 1 to 2 do
  begin
    V := MakeR(I);
    Note('V' + IntToStr(V.V));
  end;
end;

procedure WithExit(V: TR);
begin
  try
    V := MakeR(11);
    Exit;
  finally
    Note('V' + IntToStr(V.V));
  end;
end;

procedure HolderByValue(H: THolder);
begin
  Note('in' + IntToStr(H.R.V));
  H := MakeHolder(4);
  Note('H' + IntToStr(H.Tag) + ',' + IntToStr(H.R.V));
end;

procedure BigByValue(B: TBig);
begin
  Note('in' + IntToStr(B.R.V) + B.S);
  B := MakeBig(6);
  Note('B' + IntToStr(B.R.V) + B.S);
end;

function ResultOfParameter(V: TR): TR;
begin
  V := MakeR(8);
  Result := V;
end;

procedure Raising(V: TR);
begin
  try
    V := MakeBad(5);
  except
    on E: Exception do
      Note(E.Message);
  end;
  Note('V' + IntToStr(V.V));
end;

procedure RaisingOut(V: TR);
begin
  V := MakeBad(7);
end;

procedure ByValueNamed(V: TR);
begin
  Note('in' + IntToStr(V.V));
  V := MakeR(V.V);
  Note('V' + IntToStr(V.V));
end;

procedure ByValueGiven(V: TR);
begin
  Note('in' + IntToStr(V.V));
  V := SameR(V);
  Note('V' + IntToStr(V.V));
end;

procedure CopiedNamed(V: TR);
begin
  V := CopyR(V);
  Note('V' + IntToStr(V.V));
end;

procedure VarArgument(V: TR);
begin
  V := TakeVar(V);
  Note('V' + IntToStr(V.V));
end;

procedure HolderNamed(H: THolder);
begin
  Note('in' + IntToStr(H.R.V));
  H := MakeHolder(H.Tag + 1);
  Note('H' + IntToStr(H.Tag) + ',' + IntToStr(H.R.V));
end;

procedure RaisingNamed(V: TR);
begin
  try
    V := MakeBad(V.V + 1);
  except
    on E: Exception do
      Note(E.Message);
  end;
  Note('V' + IntToStr(V.V));
end;

procedure ArrByValue(A: TArr);
begin
  Note('in' + IntToStr(A[0].V) + ',' + IntToStr(A[1].V));
  A := MakeArr(7);
  Note('A' + IntToStr(A[0].V) + ',' + IntToStr(A[1].V));
end;

procedure FieldOfParameter(H: THolder);
begin
  H.R := MakeR(10);
  Note('H' + IntToStr(H.R.V));
end;

procedure Converted(V: TR);
begin
  V := 7;
  Note('V' + IntToStr(V.V));
end;

procedure Constructed(V: TR);
begin
  V := TR.Create(9);
  Note('V' + IntToStr(V.V));
end;

procedure ByVar(var V: TR);
begin
  Note('in' + IntToStr(V.V));
  V := MakeR(3);
  Note('V' + IntToStr(V.V));
end;

procedure ByOut(out V: TR);
begin
  Note('in' + IntToStr(V.V));
  V := MakeR(3);
  Note('V' + IntToStr(V.V));
end;

procedure Itself;
var
  R, S: TR;
  H: THolder;
  B: TBig;
  Rec: TRec;
  Text: TFunc<TR, string>;
  HText: TFunc<THolder, string>;
  F: TFunc<TR>;
begin
  Text :=
    function(X: TR): string
    begin
      Result := IntToStr(X.V);
    end;
  HText :=
    function(X: THolder): string
    begin
      Result := IntToStr(X.Tag) + ',' + IntToStr(X.R.V);
    end;
  F :=
    function: TR
    begin
      Result := MakeR(3);
    end;
  H.Tag := 1;
  Show('itself');
  ByValue(R);
  Show('ByValue(R)');
  ByValueTwice(R);
  Show('ByValueTwice(R)');
  OnlyWritten(R);
  Show('OnlyWritten(R)');
  Inlined(R);
  Show('Inlined(R)');
  AddressTaken(R);
  Show('AddressTaken(R)');
  ThroughInterface(R);
  Show('ThroughInterface(R)');
  ThroughVirtual(R);
  Show('ThroughVirtual(R)');
  ThroughPointer(R);
  Show('ThroughPointer(R)');
  ThroughMethod(R);
  Show('ThroughMethod(R)');
  ThroughProperty(R);
  Show('ThroughProperty(R)');
  Cast(R);
  Show('Cast(R)');
  Added(R, R);
  Show('Added(R, R)');
  InLoop(R);
  Show('InLoop(R)');
  WithExit(R);
  Show('WithExit(R)');
  Rec.Tag := 6;
  Rec.Take(R);
  Show('Rec.Take(R)');
  HolderByValue(H);
  Show('HolderByValue(H)');
  B.S := 'x';
  BigByValue(B);
  Show('BigByValue(B)');
  S := ResultOfParameter(R);
  Show('S := ResultOfParameter(R)');
  Raising(R);
  Show('Raising(R)');
  try
    RaisingOut(R);
  except
    on E: Exception do
      Note(E.Message);
  end;
  Show('RaisingOut(R)');
  TU.Put<TR>(R, F, Text);
  Show('TU.Put<TR>(R)');
  TU.PutDelegate<TR>(R, F, Text);
  Show('TU.PutDelegate<TR>(R)');
  TU.Put<THolder>(H, function: THolder begin Result := MakeHolder(8) end, HText);
  Show('TU.Put<THolder>(H)');
  WriteLn('R=', R.V, ' S=', S.V, ' H=', H.Tag, ',', H.R.V, ' B=', B.R.V, B.S);
end;

procedure Temporaries;
var
  R: TR;
  H: THolder;
  A: TArr;
  Text: TFunc<TR, string>;
begin
  Text :=
    function(X: TR): string
    begin
      Result := IntToStr(X.V);
    end;
  H.Tag := 2;
  Show('temporaries');
  ByValueNamed(R);
  Show('ByValueNamed(R)');
  ByValueGiven(R);
  Show('ByValueGiven(R)');
  CopiedNamed(R);
  Show('CopiedNamed(R)');
  VarArgument(R);
  Show('VarArgument(R)');
  HolderNamed(H);
  Show('HolderNamed(H)');
  RaisingNamed(R);
  Show('RaisingNamed(R)');
  TU.PutNamed<TR>(R, Text);
  Show('TU.PutNamed<TR>(R)');
  TU.PutCopied<TR>(R, Text);
  Show('TU.PutCopied<TR>(R)');
  ArrByValue(A);
  Show('ArrByValue(A)');
  FieldOfParameter(H);
  Show('FieldOfParameter(H)');
  Converted(R);
  Show('Converted(R)');
  Constructed(R);
  Show('Constructed(R)');
  ByVar(R);
  Show('ByVar(R)');
  ByOut(R);
  Show('ByOut(R)');
  WriteLn('R=', R.V, ' H=', H.Tag, ',', H.R.V, ' A=', A[0].V, ',', A[1].V);
end;

begin
  try
    TheMaker := TMaker.Create;
    Intf := TheMaker;
    Items.F := 12;
    Itself;
    Show('end of Itself');
    Temporaries;
    Show('end of Temporaries');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
itself: I10 I20 I30 I40
ByValue(R): I50 A50<10 in10 MakeR3:10 V13 F13
ByValueTwice(R): I60 A60<10 MakeR3:10 MakeR4:13 V17 F17
OnlyWritten(R): I70 A70<10 MakeR5:10 F15
Inlined(R): I80 A80<10 MakeR1:10 V11 F11
AddressTaken(R): I90 A90<10 MakeR2:10 P12 F12
ThroughInterface(R): I100 A100<10 Make3:10 V13 F13
ThroughVirtual(R): I110 A110<10 Make4:10 V14 F14
ThroughPointer(R): I120 A120<10 MakeR5:10 V15 F15
ThroughMethod(R): I130 A130<10 Make6:10 V16 F16
ThroughProperty(R): I140 A140<10 Get12:10 V22 F22
Cast(R): I150 A150<10 Imp8:10 V18 F18
Added(R, R): I160 A160<10 Add10+10:10 V20 F20
InLoop(R): I170 A170<10 MakeR1:10 V11 MakeR2:11 V13 F13
WithExit(R): I180 A180<10 MakeR11:10 V21 F21
Rec.Take(R): I190 A190<10 MakeR6:10 V16 F16
HolderByValue(H): I200 A200<30 in30 MakeHolder4:30 H4,34 F34
BigByValue(B): I210 A210<40 in40x MakeBig6:40 B46b6 F46
S := ResultOfParameter(R): I220 A220<10 MakeR8:10 A20<18 F18
Raising(R): I230 A230<10 MakeBad5:10 bad5 V5 F5
RaisingOut(R): I240 A240<10 MakeBad7:10 F7 bad7
TU.Put<TR>(R): I250 A250<10 I260 A260<10 F10 in10 MakeR3:10 I270 A270<13 F13 V13 F13
TU.PutDelegate<TR>(R): I280 A280<10 MakeR3:10 I290 A290<13 F13 V13 F13
TU.Put<THolder>(H): I300 A300<30 I310 A310<30 F30 in1,30 MakeHolder8:30 I320 A320<38 F38 V8,38 F38
R=10 S=18 H=1,30 B=40x
end of Itself: F40 F30 F18 F10
temporaries: I330 I340 I350 I360
ByValueNamed(R): I370 A370<330 in330 I380 MakeR330:380 A330<710 F710 V710 F710
ByValueGiven(R): I390 A390<330 in330 I400 SameR330:400 A330<730 F730 V730 F730
CopiedNamed(R): I410 A410<330 I420 I430 A430<330 CopyR330:420 F330 A330<750 F750 V750 F750
VarArgument(R): I440 A440<330 I450 TakeVar330:450 A330<780 F780 V780 F780
HolderNamed(H): I460 A460<340 in340 I470 MakeHolder3:470 A340<473 F473 H3,473 F473
RaisingNamed(R): I480 A480<330 I490 MakeBad331:490 F331 bad331 V330 F330
TU.PutNamed<TR>(R): I500 A500<330 I510 A510<330 F330 in330 I520 A520<330 A330<330 F330 I530 A530<330 F330 V330 F330
TU.PutCopied<TR>(R): I540 A540<330 I550 A550<330 F330 in330 I560 I570 A570<330 A560<330 F330 A330<330 F330 I580 A580<330 F330 V330 F330
ArrByValue(A): I590 I600 A590<350 A600<360 in350,360 I610 I620 MakeArr7:610,620 A350<617 A360<627 F617 F627 A617,627 F617 F627
FieldOfParameter(H): I630 A630<340 I640 MakeR10:640 A340<650 F650 H650 F650
Converted(R): I650 A650<330 I660 Imp7:660 A330<667 F667 V667 F667
Constructed(R): I670 A670<330 I680 Create9:680 A330<689 F689 V689 F689
ByVar(R): in330 I690 MakeR3:690 A330<693 F693 V693
ByOut(R): F693 I700 in700 I710 MakeR3:710 A700<713 F713 V713
R=713 H=2,340 A=350,360
end of Temporaries: F350 F360 F340 F713
*)
