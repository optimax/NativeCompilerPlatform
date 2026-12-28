program ParenthesizedStatements;

{ An expression as a statement, in parentheses or not, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Parenthesized
  Call as a Statement"): in parentheses it is the statement without them. A routine's, a method's, a procedural value's
  and a property reader's call is a call, a procedural value's of parameters without defaults E2035; a System function
  that dcc64 calls (Copy, Pos, Sqrt, Length of a long string) is a call, one that it makes inline (Abs, Ord, Chr, Round,
  Length of a short string or a constant) E2014, as any other value; Ord, Hi, Lo and Length of a short string are named
  Integer, a real value Double. }

{$APPTYPE CONSOLE}

type
  TQ = procedure(A: Integer);
  TQD = procedure(A: Integer = 3);
  TFn = function: Integer;
  TFA = function(A: Integer): Integer;
  TR = reference to function: Integer;
  TE = (eA, eB);
  TF = class
    FV: Integer;
    procedure M;
    function G: Integer;
    function H(A: Integer): Integer;
    function GetP: Integer;
    property P: Integer read GetP;
    property PF: Integer read FV;
    class function CG: Integer;
  end;

procedure TF.M; begin end;
function TF.G: Integer; begin Result := 1; end;
function TF.H(A: Integer): Integer; begin Result := A; end;
function TF.GetP: Integer; begin Result := 2; end;
class function TF.CG: Integer; begin Result := 3; end;
function GetValue: Integer; begin Result := 5; end;
function Twice(A: Integer): Integer; begin Result := 2 * A; end;
procedure Proc; begin end;
procedure Take(A: Integer); begin end;

var
  F: TF; S: string; QA: TQ; QD: TQD; QB: procedure; FV: TFn; FA: TFA; R: TR; I: Integer; D: Double;
  C: Char; AC: AnsiChar; W: Word; SS: ShortString; S5: string[5]; E: TE; B: Boolean; P: Pointer; SG: Single;
  CU: Currency; AS1: AnsiString; SA: array[1..4] of Integer; A: array of Integer; PC: PChar; V: Variant;
begin
  // Calls, in parentheses as without them.
  (GetValue);
  (GetValue());
  ((GetValue));
  (F.M);
  (F.G);
  (F.G());
  (F.H(1));
  (F.P);
  F.P;
  (TF.CG);
  (Proc);
  (Twice(2));
  (FV);
  (FV());
  (QB);
  (QD);
  (FA(1));
  (R);
  (R());
  (Take(1));
  (Pos('a', S));
  (Copy(S, 1, 1));
  (Length(S));
  (Sqrt(D));
  (UpCase('a'));
  Length(AS1);
  Length(A);
  High(S);
  Length(PC);
  Length(V);
  Round(CU);
  (Round(CU));
  // A procedural value or a routine of parameters named alone: E2035.
  (QA);
  QA;
  (FA);
  (Take);
  Take;
  // A value: E2014.
  (F.PF);
  (I);
  (I + 1);
  (S);
  D + 1;
  (2.5);
  SG;
  SG + 1;
  (Pi);
  Pi;
  // A System function dcc64 makes inline: E2014.
  (Abs(I));
  Abs(I);
  Abs(D);
  Abs(SG);
  Abs(CU);
  Sqr(D);
  Chr(65);
  (Chr(I));
  Ord(C);
  (Ord('a'));
  Ord(AC);
  Ord(E);
  Ord(B);
  Hi(W);
  Lo(W);
  Odd(I);
  Succ(C);
  Pred(E);
  Round(D);
  Trunc(D);
  Trunc(CU);
  Swap(W);
  SizeOf(I);
  Assigned(P);
  Addr(I);
  Concat(S, S);
  Length(SS);
  Length(S5);
  Length('abc');
  High(SS);
  High(SA);
  Low(SA);
  High(I);
  High(E);
  Low(A);
  // Ord, Hi, Lo and Length of a short string named Integer in E2010 too.
  S := Ord(C);
  S := Ord(AC);
  S := Ord(B);
  S := Hi(W);
  S := Lo(I);
  S := Length(SS);
  P := Ord('a');
end.
