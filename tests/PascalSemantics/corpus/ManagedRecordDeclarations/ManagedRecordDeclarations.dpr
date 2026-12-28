program ManagedRecordDeclarations;

{ A custom managed record's typed constant, variable given a value, variable declared absolute and thread variable, as
  dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed
  Constant, Initialized, Thread and Absolute Variables, as dcc64"): E2635 at the =, E2632 at the =, E2634 at absolute and
  E2653 after the type, named or not, for a record of Initialize, Finalize or Assign (E2653 not for Assign alone), one
  holding one in a field, a static array or an old-style object, a generic record's instance, a class's or a record's
  typed constant and a routine's too; none for an old-style object itself, a dynamic array, a type a generic body leaves
  open, a record of a string; the value's and the target's errors after them, E2195, E2196, E2194 and E2190 beside them,
  each within the flood control's 10 columns. }

uses
  System.SysUtils;

type
  TR = record
    V: Integer;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
  end;
  TI = record
    V: Integer;
    class operator Initialize(out R: TI);
  end;
  TF = record
    V: Integer;
    class operator Finalize;
  end;
  TA = record
    V: Integer;
    class operator Assign(var L: TA; const [ref] R: TA);
  end;
  TH = record
    N: Integer;
    R: TR;
  end;
  THA = record
    N: Integer;
    A: TA;
  end;
  TS = array[0..1] of TR;
  TOb = object
    R: TR;
  end;
  TRO = record
    O: TOb;
  end;
  TG<T> = record
    F: T;
  end;
  TGM<T> = record
    N: Integer;
    F: T;
    class operator Initialize(out R: TGM<T>);
  end;
  TStr = record
    S: string;
  end;
  TGen<T> = class
  const
    K: TGM<T> = (N: 1);
    procedure P;
  end;
  TC = class
  const
    K: TR = (V: 1);
  end;
  TX = record
  const
    K: TA = (V: 1);
  end;

class operator TR.Initialize(out R: TR);
begin
  R.V := 0;
end;

class operator TR.Finalize(var R: TR);
begin
end;

class operator TI.Initialize(out R: TI);
begin
  R.V := 0;
end;

class operator TF.Finalize;
begin
end;

class operator TA.Assign(var L: TA; const [ref] R: TA);
begin
  L.V := R.V;
end;

class operator TGM<T>.Initialize(out R: TGM<T>);
begin
  R.N := 0;
end;

const
  KR: TR = (V: 1);
  KI: TI = (V: 1);
  KF: TF = (V: 1);
  KA: TA = (V: 1);
  KH: TH = (N: 1; R: (V: 1));
  KS: TS = ((V: 1), (V: 2));
  KRO: TRO = (O: (R: (V: 1)));
  KG: TG<TR> = (F: (V: 1));
  KGM: TGM<Integer> = (N: 1);
  KOb: TOb = (R: (V: 1));
  KGI: TG<Integer> = (F: 1);
  KStr: TStr = (S: 'a');
  KD: TArray<TR> = nil;
  KV: TR = (V: 'a');
  KW: TR =                    (V: 'a');
  KM: TR = 5;
  X0:M0=1;K0:TR=(V:5);
  X1:M1=1; K1:TR=(V:5);

var
  VR: TR = (V: 1);
  VA: TA = (V: 1);
  VS: TS = ((V: 1), (V: 2));
  VG: TG<TR> = (F: (V: 1));
  VStr: TStr = (S: 'a');
  VV1, VV2: TR = (V: 1);
  VW: TR =                    (V: 'a');
  BR: TR;
  BI: Integer;
  BOb: TOb;
  AR: TR absolute BR;
  AA: TA absolute BI;
  AH: TH absolute BR;
  ARO: TRO absolute BR;
  AOb: TOb absolute BOb;
  IR: Integer absolute BR;
  AM: TR absolute            Missing2;
  AN: TR absolute Missing3;
  A4:Integer absolute 5;X4:M4;
  A5:Integer absolute 5;  X5:M5;
  X6:M6;  V6:TR=(V:5);
  X7:M7;   V7:TR=(V:5);

threadvar
  TTR: TR;
  TTI: TI;
  TTF: TF;
  TTA: TA;
  TTHA: THA;
  TTH: TH;
  TTS: TS;
  TTRO: TRO;
  TTG: TG<TR>;
  TTGM: TGM<Integer>;
  TTOb: TOb;
  TTD: TArray<TR>;
  TT1, TT2: TR;
  TTV: TR = (V: 1);
  TTW: TR =                    (V: 1 +                    'a');
  TTX: Integer = 1;
  TTY, TTZ: Integer = 1 +                    'a';
  TTB: TR absolute BR;
  TTC: Integer absolute             Missing8;
  TTE: TA absolute BI;
  X9:M9;  T9:TR;
  X10:M10;   T10:TR;

procedure Locals(const P: TR; var W: TR);
const
  LK: TR = (V: 1);
var
  LV: TR = (V: 1);
  LB: TR;
  LX: TR absolute LB;
  LP: TR absolute P;
  LW: TR absolute W;

  procedure Nested;
  const
    NK: TA = (V: 1);
  begin
  end;

begin
  Nested;
end;

procedure TGen<T>.P;
var
  Y: TGM<T>;
  X: TGM<T> absolute Y;
begin
end;

var
  G: TGen<TR>;

begin
  WriteLn(KR.V, VR.V, AR.V, TTR.V, TC.K.V, TX.K.V);
end.
