program DefaultRecordsReleased;

{ Default(T) assigned to a record or a static array holding interfaces, as dcc64 37.0 assigns it (TO-DO-PAS "Native
  Pascal: Default(T) Assigned to a Record Releases Its Fields From the Last"): the place is finalized as Finalize
  finalizes it, a record's fields from the last, a record field's own fields in its place among them, a static array's
  elements from the first, then made zero, where a copy (P := Q) releases the fields from the first. So for a local, a
  global, a field of a record or of an object, a property's field, an element of a static, a dynamic or an open array, a
  var parameter, Result, P^ and a with statement's field, the place's calls made once. In a generic body, Default of a
  type made of a type parameter (Default(T), Default(TBox<T>)) is a copy, its fields released from the first, and
  Default of another type is finalized. Finalize(P) releases the fields in the same order; Initialize(P) makes them nil
  without releasing them. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  INum = interface
    ['{5A1D7E30-1111-4222-8333-944455556666}']
    function N: Integer;
  end;

  TNum = class(TInterfacedObject, INum)
    FN: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function N: Integer;
  end;

  TPair = record
    A, B: INum;
  end;
  PPair = ^TPair;

  TTriple = array[0..2] of INum;

  TOuter = record
    X: INum;
    Inner: TPair;
    Y: INum;
  end;

  TWithArray = record
    X: INum;
    T: array[0..1] of INum;
    Y: INum;
  end;

  TPairs = array[0..1] of TPair;

  TMixed = record
    S: string;
    A: INum;
    N: Integer;
    B: INum;
  end;

  THolder = class
    FP: TPair;
    FQ: TPair;
    procedure SetQ(const Value: TPair);
    property P: TPair read FP write FP;
    property Q: TPair read FQ write SetQ;
  end;

  TRecHolder = record
    FP: TPair;
    property P: TPair read FP write FP;
  end;

  TBox<T> = record
    A, B: T;
  end;

  TSlot<T> = class
    Slot: T;
    Pair: TPair;
    Box: TBox<T>;
    procedure ClearSlot;
    procedure ClearPair;
    procedure ClearBox;
  end;

var
  G: TPair;
  GH: THolder;

constructor TNum.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
end;

destructor TNum.Destroy;
begin
  WriteLn('destroy ', FN);
  inherited;
end;

function TNum.N: Integer;
begin
  Result := FN;
end;

procedure THolder.SetQ(const Value: TPair);
begin
  WriteLn('setter');
  FQ := Value;
end;

procedure TSlot<T>.ClearSlot;
begin
  Slot := Default(T);
end;

procedure TSlot<T>.ClearPair;
begin
  Pair := Default(TPair);
end;

procedure TSlot<T>.ClearBox;
begin
  Box := Default(TBox<T>);
end;

procedure Clear(var P: TPair);
begin
  P := Default(TPair);
  WriteLn('var cleared');
end;

procedure OpenClear(var A: array of TPair);
begin
  A[1] := Default(TPair);
  WriteLn('open cleared');
end;

function Made: TPair;
begin
  Result.A := TNum.Create(121);
  Result.B := TNum.Create(122);
  Result := Default(TPair);
  WriteLn('result cleared');
end;

function Idx: Integer;
begin
  WriteLn('idx');
  Result := 1;
end;

function GetHolder: THolder;
begin
  WriteLn('holder');
  Result := GH;
end;

procedure Locals;
var
  P, Q: TPair;
  T: TTriple;
  O: TOuter;
  W: TWithArray;
  M: TMixed;
  Ps: TPairs;
begin
  WriteLn('-- local');
  P.A := TNum.Create(21);
  P.B := TNum.Create(22);
  P := Default(TPair);
  WriteLn('-- copy');
  P.A := TNum.Create(31);
  P.B := TNum.Create(32);
  Q.A := TNum.Create(41);
  Q.B := TNum.Create(42);
  P := Q;
  WriteLn('-- default of copy');
  Q := Default(TPair);
  P := Default(TPair);
  WriteLn('-- static array');
  T[0] := TNum.Create(51);
  T[1] := TNum.Create(52);
  T[2] := TNum.Create(53);
  T := Default(TTriple);
  WriteLn('-- record of record');
  O.X := TNum.Create(61);
  O.Inner.A := TNum.Create(62);
  O.Inner.B := TNum.Create(63);
  O.Y := TNum.Create(64);
  O := Default(TOuter);
  WriteLn('-- record of array');
  W.X := TNum.Create(71);
  W.T[0] := TNum.Create(72);
  W.T[1] := TNum.Create(73);
  W.Y := TNum.Create(74);
  W := Default(TWithArray);
  WriteLn('-- mixed');
  M.S := 'text';
  M.A := TNum.Create(81);
  M.N := 5;
  M.B := TNum.Create(82);
  M := Default(TMixed);
  WriteLn('mixed [', M.S, '] ', M.N);
  WriteLn('-- array of records');
  Ps[0].A := TNum.Create(91);
  Ps[0].B := TNum.Create(92);
  Ps[1].A := TNum.Create(93);
  Ps[1].B := TNum.Create(94);
  Ps := Default(TPairs);
  WriteLn('-- element');
  Ps[0].A := TNum.Create(101);
  Ps[0].B := TNum.Create(102);
  Ps[1].A := TNum.Create(103);
  Ps[1].B := TNum.Create(104);
  Ps[1] := Default(TPair);
  WriteLn('-- field of record');
  O.Inner.A := TNum.Create(111);
  O.Inner.B := TNum.Create(112);
  O.Inner := Default(TPair);
  WriteLn('-- finalize');
  P.A := TNum.Create(131);
  P.B := TNum.Create(132);
  Finalize(P);
  WriteLn('-- finalize array');
  T[0] := TNum.Create(141);
  T[1] := TNum.Create(142);
  T[2] := TNum.Create(143);
  Finalize(T);
  WriteLn('-- finalize outer');
  O.X := TNum.Create(151);
  O.Inner.A := TNum.Create(152);
  O.Inner.B := TNum.Create(153);
  O.Y := TNum.Create(154);
  Finalize(O);
  WriteLn('-- end of locals');
end;

procedure Others;
var
  P: TPair;
  PP: PPair;
  H: THolder;
  D: array of TPair;
  Arr: array[0..1] of TPair;
begin
  WriteLn('-- global');
  G.A := TNum.Create(201);
  G.B := TNum.Create(202);
  G := Default(TPair);
  WriteLn('-- object field');
  H := THolder.Create;
  H.FP.A := TNum.Create(211);
  H.FP.B := TNum.Create(212);
  H.FP := Default(TPair);
  WriteLn('-- field property');
  H.FP.A := TNum.Create(213);
  H.FP.B := TNum.Create(214);
  H.P := Default(TPair);
  WriteLn('-- setter property');
  H.FQ.A := TNum.Create(215);
  H.FQ.B := TNum.Create(216);
  H.Q := Default(TPair);
  H.Free;
  WriteLn('-- dynamic array element');
  SetLength(D, 2);
  D[1].A := TNum.Create(221);
  D[1].B := TNum.Create(222);
  D[1] := Default(TPair);
  WriteLn('-- open array element');
  Arr[1].A := TNum.Create(223);
  Arr[1].B := TNum.Create(224);
  OpenClear(Arr);
  WriteLn('-- var parameter');
  P.A := TNum.Create(231);
  P.B := TNum.Create(232);
  Clear(P);
  WriteLn('-- result');
  P := Made;
  WriteLn('-- pointer');
  New(PP);
  PP^.A := TNum.Create(233);
  PP^.B := TNum.Create(234);
  PP^ := Default(TPair);
  Dispose(PP);
  WriteLn('-- initialize');
  P.A := TNum.Create(241);
  P.B := TNum.Create(242);
  Initialize(P);
  WriteLn('initialized ', P.A = nil, ' ', P.B = nil);
  P.A := TNum.Create(251);
  P.B := TNum.Create(252);
  WriteLn('-- end of others');
end;

procedure Places;
var
  Ps: array[0..2] of TPair;
  D: array of TPair;
  R: TRecHolder;
begin
  WriteLn('-- element of a called index');
  Ps[1].A := TNum.Create(261);
  Ps[1].B := TNum.Create(262);
  Ps[Idx] := Default(TPair);
  SetLength(D, 3);
  D[1].A := TNum.Create(263);
  D[1].B := TNum.Create(264);
  D[Idx] := Default(TPair);
  WriteLn('-- field of a called object');
  GH := THolder.Create;
  GH.FP.A := TNum.Create(265);
  GH.FP.B := TNum.Create(266);
  GetHolder.FP := Default(TPair);
  GH.FP.A := TNum.Create(267);
  GH.FP.B := TNum.Create(268);
  GetHolder.P := Default(TPair);
  WriteLn('-- record property');
  R.FP.A := TNum.Create(269);
  R.FP.B := TNum.Create(270);
  R.P := Default(TPair);
  WriteLn('-- with');
  with GH do
  begin
    FP.A := TNum.Create(271);
    FP.B := TNum.Create(272);
    FP := Default(TPair);
  end;
  GH.Free;
  WriteLn('-- end of places');
end;

procedure Generic;
var
  S: TSlot<TPair>;
  SI: TSlot<INum>;
  B: TBox<INum>;
begin
  S := TSlot<TPair>.Create;
  SI := TSlot<INum>.Create;
  WriteLn('-- default of a type parameter');
  S.Slot.A := TNum.Create(301);
  S.Slot.B := TNum.Create(302);
  S.ClearSlot;
  WriteLn('-- default of a record in a generic body');
  S.Pair.A := TNum.Create(303);
  S.Pair.B := TNum.Create(304);
  S.ClearPair;
  WriteLn('-- default of a record of a type parameter');
  SI.Box.A := TNum.Create(305);
  SI.Box.B := TNum.Create(306);
  SI.ClearBox;
  WriteLn('-- default of its instance outside');
  B.A := TNum.Create(307);
  B.B := TNum.Create(308);
  B := Default(TBox<INum>);
  S.Free;
  SI.Free;
  WriteLn('-- end of generic');
end;

begin
  Locals;
  Others;
  Places;
  Generic;
  WriteLn('after');
end.

(* Output:
-- local
destroy 22
destroy 21
-- copy
destroy 31
destroy 32
-- default of copy
destroy 42
destroy 41
-- static array
destroy 51
destroy 52
destroy 53
-- record of record
destroy 64
destroy 63
destroy 62
destroy 61
-- record of array
destroy 74
destroy 72
destroy 73
destroy 71
-- mixed
destroy 82
destroy 81
mixed [] 0
-- array of records
destroy 92
destroy 91
destroy 94
destroy 93
-- element
destroy 104
destroy 103
-- field of record
destroy 112
destroy 111
-- finalize
destroy 132
destroy 131
-- finalize array
destroy 141
destroy 142
destroy 143
-- finalize outer
destroy 154
destroy 153
destroy 152
destroy 151
-- end of locals
destroy 102
destroy 101
-- global
destroy 202
destroy 201
-- object field
destroy 212
destroy 211
-- field property
destroy 214
destroy 213
-- setter property
setter
destroy 215
destroy 216
-- dynamic array element
destroy 222
destroy 221
-- open array element
destroy 224
destroy 223
open cleared
-- var parameter
destroy 232
destroy 231
var cleared
-- result
destroy 122
destroy 121
result cleared
-- pointer
destroy 234
destroy 233
-- initialize
initialized TRUE TRUE
-- end of others
destroy 252
destroy 251
-- element of a called index
idx
destroy 262
destroy 261
idx
destroy 264
destroy 263
-- field of a called object
holder
destroy 266
destroy 265
holder
destroy 268
destroy 267
-- record property
destroy 270
destroy 269
-- with
destroy 272
destroy 271
-- end of places
-- default of a type parameter
destroy 301
destroy 302
-- default of a record in a generic body
destroy 304
destroy 303
-- default of a record of a type parameter
destroy 305
destroy 306
-- default of its instance outside
destroy 308
destroy 307
-- end of generic
after
*)
