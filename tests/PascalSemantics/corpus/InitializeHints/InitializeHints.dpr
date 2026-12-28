program InitializeHints;

{ Initialize and Finalize of a value whose type needs neither, as dcc64 37.0 hints them: H2243, of a pointer or nil
  H2244, at the call's end, after the argument's own errors (E2003, and E2197 for what is no variable, in parentheses
  too); nothing for a string, a Variant, an interface, a dynamic array, a reference to value, a record with the class
  operator Initialize or a managed field, a static array of managed elements, a generic body's value of its type
  parameter, nor where hints are off. A local named in them alone is declared but never used (H2164), as dcc64 drops
  the calls. (TO-DO-PAS "Native Pascal: H2243 for Initialize(I) Named With Its Parentheses, as dcc64", its probes.) }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TSRec = record S: string; end;
  TMR = record
    X: Integer;
    class operator Initialize(out Dest: TMR);
  end;
  TE = (Red, Green);
  TCls = class of TObject;
  TM = procedure of object;
  TR = reference to procedure;
  TG<T> = class
    F: T;
    procedure M;
  end;
  TC = class
    A: array[0..1] of Integer;
    procedure N;
  end;

class operator TMR.Initialize(out Dest: TMR); begin end;

procedure TG<T>.M;
begin
  Initialize(F);
end;

procedure TC.N;
begin
  Initialize(A);
  Finalize(A, 2);
end;

procedure Local;
var
  L: Integer;
begin
  Initialize(L);
  Finalize(L);
end;

var
  I: Integer; S: string; R: TRec; SR: TSRec; MR: TMR; A: array[0..1] of Integer; AS1: array[0..1] of string;
  P: Pointer; PI: PInteger; PC: PChar; E: TE; D: Double; SS: ShortString; V: Variant; DA: array of Integer;
  O: TObject; Intf: IInterface; C: TCls; M: TM; RP: TR; F: file; T: Text; WS: WideString;

procedure Values(const OA: array of Integer; var X: Integer; const CS: string);
begin
  Initialize(OA);
  Initialize(X);
  Finalize(CS);
  Initialize((I));
  Initialize(I + 1);
  Initialize(nil);
  Initialize(Missing);
end;

begin
  Local;
  Initialize(I);
  Finalize(I);
  Initialize(S);
  Finalize(S);
  Initialize(R);
  Initialize(SR);
  Initialize(MR);
  Initialize(A);
  Initialize(AS1);
  Initialize(P);
  Initialize(PI);
  Initialize(PC);
  Initialize(PI^);
  Initialize(E);
  Initialize(D);
  Initialize(SS);
  Initialize(V);
  Initialize(DA);
  Initialize(O);
  Initialize(Intf);
  Initialize(C);
  Initialize(M);
  Initialize(RP);
  Initialize(F);
  Initialize(T);
  Initialize(WS);
  Initialize(I, 2);
  Finalize(AS1, 2);
  Initialize(A[0]);
  Initialize(R.X);
  {$HINTS OFF}
  Initialize(D);
  {$HINTS ON}
  Values([], I, S);
end.
