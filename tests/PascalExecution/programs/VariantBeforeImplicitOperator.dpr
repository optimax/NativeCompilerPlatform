program VariantBeforeImplicitOperator;

{ Overloads of a record that a class operator Implicit converts to and of a Variant, as dcc64 37.0 chooses between them
  (TO-DO-PAS "Native Pascal: A Variant Overload Before a Record's Implicit Operator"): a conversion to a Variant ranks
  before one by an operator, whatever the operator takes (an Integer or a Byte as it is, an integer constant, a string,
  an AnsiString, a Char, a Double from an Integer or an Extended), and an operator before a conversion that loses values
  (TakeRB(I) TR's, TakeT(S) TS's), but one whose operator loses values on its way after the plain one that loses them
  (TakeX(I) Word's, TakeQ(I64) Double's). Of two parameters, the overload whose worst conversion is the Variant's wins
  over one whose worst is an operator's. }

{$APPTYPE CONSOLE}

type
  TR = record
    V: Integer;
    class operator Implicit(N: Integer): TR;
  end;

  TS = record
    S: string;
    class operator Implicit(const S: string): TS;
  end;

  TB = record
    B: Byte;
    class operator Implicit(N: Byte): TB;
  end;

  TD = record
    D: Double;
    class operator Implicit(D: Double): TD;
  end;

class operator TR.Implicit(N: Integer): TR; begin Result.V := N; end;
class operator TS.Implicit(const S: string): TS; begin Result.S := S; end;
class operator TB.Implicit(N: Byte): TB; begin Result.B := N; end;
class operator TD.Implicit(D: Double): TD; begin Result.D := D; end;

procedure Take(R: TR); overload; begin Write(' TR'); end;
procedure Take(V: Variant); overload; begin Write(' Variant'); end;
procedure TakeS(R: TS); overload; begin Write(' TS'); end;
procedure TakeS(V: Variant); overload; begin Write(' Variant'); end;
procedure TakeB(R: TB); overload; begin Write(' TB'); end;
procedure TakeB(V: Variant); overload; begin Write(' Variant'); end;
procedure TakeD(R: TD); overload; begin Write(' TD'); end;
procedure TakeD(V: Variant); overload; begin Write(' Variant'); end;
procedure TakeRB(R: TR); overload; begin Write(' TR'); end;
procedure TakeRB(B: Byte); overload; begin Write(' Byte'); end;
procedure TakeT(R: TS); overload; begin Write(' TS'); end;
procedure TakeT(A: AnsiString); overload; begin Write(' AnsiString'); end;
procedure TakeX(R: TB); overload; begin Write(' TB'); end;
procedure TakeX(W: Word); overload; begin Write(' Word'); end;
procedure TakeY(R: TR); overload; begin Write(' TR'); end;
procedure TakeY(W: Word); overload; begin Write(' Word'); end;
procedure TakeQ(R: TR); overload; begin Write(' TR'); end;
procedure TakeQ(D: Double); overload; begin Write(' Double'); end;
procedure TakeRV(R: TR; N: Integer); overload; begin Write(' TR, Integer'); end;
procedure TakeRV(V: Variant; N: Int64); overload; begin Write(' Variant, Int64'); end;
procedure TakeM(R: TR; B: Byte); overload; begin Write(' TR, Byte'); end;
procedure TakeM(V: Variant; N: Integer); overload; begin Write(' Variant, Integer'); end;
procedure TakeN(R: TR; N: Integer); overload; begin Write(' TR, Integer'); end;
procedure TakeN(N: Integer; V: Variant); overload; begin Write(' Integer, Variant'); end;

var
  I: Integer;
  B: Byte;
  W: Word;
  I64: Int64;
  S: string;
  A: AnsiString;
  C: Char;
  D: Double;
  E: Extended;
begin
  I := 5; B := 6; W := 9; I64 := 7; S := 's'; A := 'a'; C := 'c'; D := 1.5; E := 2.5;
  Write('TR:');
  Take(I); Take(5); Take(B); Take(W); Take(I64);
  WriteLn;
  Write('TS:');
  TakeS(S); TakeS('xy'); TakeS(A); TakeS(C);
  WriteLn;
  Write('TB:');
  TakeB(B); TakeB(I); TakeB(200);
  WriteLn;
  Write('TD:');
  TakeD(D); TakeD(I); TakeD(E);
  WriteLn;
  Write('lossy:');
  TakeRB(I); TakeT(S); TakeX(I); TakeY(I64); TakeQ(I64);
  WriteLn;
  Write('two:');
  TakeRV(I, I); TakeM(I, I); TakeN(I, I);
  WriteLn;
end.

(* Output:
TR: Variant Variant Variant Variant Variant
TS: Variant Variant Variant Variant
TB: Variant Variant Variant
TD: Variant Variant Variant
lossy: TR TS Word Word Double
two: Variant, Int64 Variant, Integer Integer, Variant
*)
