program GenericSizeOfDefaults;

{$APPTYPE CONSOLE}

{ A parameter's default of SizeOf of a type parameter in a generic's declaration (X: Integer = SizeOf(T)), of an expression
  of it, and of the type's true constant of it, given to each call as the instance's real size, by the user's answer (b) to
  TO-DO-PAS "Native Pascal: A Parameter's Default of SizeOf(T) in a Generic Type, as dcc64?": a generic class's and a generic
  record's methods called through instances and in the body, a generic method's with its type arguments given and inferred,
  an interface's, a nested class's, a class-constrained one's, a virtual method's override, a procedural type's and a
  reference to type's, a class lowered as a template (an abstract method) and its generic method, called in its body and
  in another generic's, and a unit's. dcc64 37.0 compiles these but gives other values (4 for every unconstrained T, 0 in
  the body and where the type arguments are inferred, 0 for the true constant), and fails with F2084 on the procedural
  types. The output is npas's by the user's answer. }

uses
  System.SysUtils, GenericSizeOfDefaultsUnit;

type
  TRec = record
    A, B, C: Int64;
  end;

  TBox<T> = class
    const RS = SizeOf(T);
    procedure Run(X: Integer = SizeOf(T));
    procedure Twice(X: Integer = SizeOf(T) * 2);
    procedure Named(X: Integer = RS);
    procedure Wide(X: Int64 = SizeOf(T); D: Double = SizeOf(T) / 2);
    procedure Narrow(B: Byte = SizeOf(T) * 100; S: ShortInt = SizeOf(T) - 5; C: Cardinal = SizeOf(T) - 5);
    procedure Chars(C: Char = Chr(SizeOf(T) + 64); B: Boolean = Odd(SizeOf(T)));
    procedure Divs(X: Integer = SizeOf(T) div (SizeOf(T) - SizeOf(T)));
    procedure Inner;
  end;

  TRBox<T> = record
    procedure Run(const Name: string; X: Integer = SizeOf(T));
  end;

  TUtil = class
    class procedure G<T>(X: Integer = SizeOf(T));
    class procedure H<T>(const V: T; X: Integer = SizeOf(T));
  end;

  IRun<T> = interface
    procedure Run(X: Integer = SizeOf(T));
  end;

  TRun<T> = class(TInterfacedObject, IRun<T>)
    procedure Run(X: Integer = SizeOf(T));
  end;

  TOuter<T> = class
  type
    TInner = class
      procedure Run(X: Integer = SizeOf(T));
    end;
  end;

  TCls<T: class> = class
    procedure Run(X: Integer = SizeOf(T));
  end;

  TBase<T> = class
    procedure Run(X: Integer = SizeOf(T)); virtual;
  end;

  TDerived<T> = class(TBase<T>)
    procedure Run(X: Integer = SizeOf(T) + 1); override;
  end;

  TFn<T> = procedure(X: Integer = SizeOf(T));
  TRef<T> = reference to procedure(X: Integer = SizeOf(T));

  TTpl<T> = class
    procedure Run(X: Integer = SizeOf(T));
    procedure M<U>(X: Integer = SizeOf(T) * 100 + SizeOf(U));
    procedure Inner;
    procedure Show; virtual; abstract;
  end;

  TTplImpl<T> = class(TTpl<T>)
    procedure Show; override;
  end;

  TOther<U> = class
    procedure Call;
  end;

procedure TBox<T>.Run(X: Integer);
begin
  WriteLn('Run: ', X);
end;

procedure TBox<T>.Twice(X: Integer);
begin
  WriteLn('Twice: ', X);
end;

procedure TBox<T>.Named(X: Integer);
begin
  WriteLn('Named: ', X);
end;

procedure TBox<T>.Wide(X: Int64; D: Double);
begin
  WriteLn('Wide: ', X, ' ', D:0:1);
end;

procedure TBox<T>.Narrow(B: Byte; S: ShortInt; C: Cardinal);
begin
  WriteLn('Narrow: ', B, ' ', S, ' ', C);
end;

procedure TBox<T>.Chars(C: Char; B: Boolean);
begin
  WriteLn('Chars: ', C, ' ', B);
end;

procedure TBox<T>.Divs(X: Integer);
begin
  WriteLn('Divs: ', X);
end;

procedure TBox<T>.Inner;
begin
  Run;
  Named;
end;

procedure TRBox<T>.Run(const Name: string; X: Integer);
begin
  WriteLn('record ', Name, ': ', X);
end;

class procedure TUtil.G<T>(X: Integer);
begin
  WriteLn('G: ', X);
end;

class procedure TUtil.H<T>(const V: T; X: Integer);
begin
  WriteLn('H: ', X);
end;

procedure TRun<T>.Run(X: Integer);
begin
  WriteLn('interface: ', X);
end;

procedure TOuter<T>.TInner.Run(X: Integer);
begin
  WriteLn('nested: ', X);
end;

procedure TCls<T>.Run(X: Integer);
begin
  WriteLn('class: ', X);
end;

procedure TBase<T>.Run(X: Integer);
begin
  WriteLn('base: ', X);
end;

procedure TDerived<T>.Run(X: Integer);
begin
  WriteLn('derived: ', X);
end;

procedure Shown(X: Integer);
begin
  WriteLn('procedural: ', X);
end;

procedure TTpl<T>.Run(X: Integer);
begin
  WriteLn('template Run: ', X);
end;

procedure TTpl<T>.M<U>(X: Integer);
begin
  WriteLn('template M: ', X);
end;

procedure TTpl<T>.Inner;
begin
  Run;
  M<Byte>;
  M<T>;
end;

procedure TTplImpl<T>.Show;
begin
  WriteLn('Show');
end;

procedure TOther<U>.Call;
var
  B: TTpl<U>;
begin
  B := TTplImpl<U>.Create;
  B.Run;
  B.M<Word>;
  B.Inner;
  B.Free;
end;

var
  BI: TBox<Integer>;
  BR: TBox<TRec>;
  BB: TBox<Byte>;
  RR: TRBox<TRec>;
  RT: TRBox<string>;
  R: TRec;
  I: IRun<TRec>;
  N: TOuter<TRec>.TInner;
  C: TCls<TObject>;
  BD: TBase<TRec>;
  F: TFn<TRec>;
  G: TRef<Word>;
  T: TTpl<TRec>;
  O: TOther<Byte>;
  UB: TUnitBox<TRec>;
begin
  try
    BI := TBox<Integer>.Create;
    BR := TBox<TRec>.Create;
    BB := TBox<Byte>.Create;
    BI.Run;
    BR.Run;
    BB.Run;
    BI.Twice;
    BR.Twice;
    BI.Named;
    BR.Named;
    BI.Wide;
    BR.Wide;
    BI.Narrow;
    BB.Narrow;
    BI.Chars;
    BB.Chars;
    BI.Divs;
    BI.Run(7);
    BI.Inner;
    BR.Inner;
    RR.Run('TRec');
    RT.Run('string');
    TUtil.G<Byte>;
    TUtil.G<TRec>;
    TUtil.H<TRec>(R);
    TUtil.H(R);
    TUtil.H(Byte(1));
    I := TRun<TRec>.Create;
    I.Run;
    N := TOuter<TRec>.TInner.Create;
    N.Run;
    C := TCls<TObject>.Create;
    C.Run;
    BD := TDerived<TRec>.Create;
    BD.Run;
    F := Shown;
    F;
    G := Shown;
    G;
    T := TTplImpl<TRec>.Create;
    T.Run;
    T.M<Integer>;
    T.Inner;
    O := TOther<Byte>.Create;
    O.Call;
    UB := TUnitBox<TRec>.Create;
    UB.Run;
    UB.Inner;
    UnitCall;
    BI.Free;
    BR.Free;
    BB.Free;
    N.Free;
    C.Free;
    BD.Free;
    T.Free;
    O.Free;
    UB.Free;
  except
    on E: Exception do
      WriteLn('Exception ', E.Message);
  end;
end.

(* Output:
Run: 4
Run: 24
Run: 1
Twice: 8
Twice: 48
Named: 4
Named: 24
Wide: 4 2.0
Wide: 24 12.0
Narrow: 144 -1 4294967295
Narrow: 100 -4 4294967292
Chars: D FALSE
Chars: A TRUE
Divs: 0
Run: 7
Run: 4
Named: 4
Run: 24
Named: 24
record TRec: 24
record string: 8
G: 1
G: 24
H: 24
H: 24
H: 1
interface: 24
nested: 24
class: 8
derived: 24
procedural: 24
procedural: 2
template Run: 24
template M: 2404
template Run: 24
template M: 2401
template M: 2424
template Run: 1
template M: 102
template Run: 1
template M: 101
template M: 101
unit Run: 24 25
unit Run: 24 25
unit Run: 8 9
unit Run: 8 9
*)

(* Libraries: GenericSizeOfDefaultsUnit *)
