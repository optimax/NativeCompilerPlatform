program ProceduralValueErrors;

{ A routine given to a procedural type of another signature, assigned, as an argument or as a typed constant's value
  (TO-DO-PAS "Native Pascal: E2009 for Procedural Values of Another Signature"), on dcc64 37.0's lines, each the first
  of these that differs, in dcc64's order: the calling convention (E2009; winapi is stdcall), the result (E2010, naming
  a routine 'Procedure' and a method 'Procedure of object'), a method against a regular routine (E2009, the type's kind
  named first), the parameters' count, a default one's included, or their modifiers (E2009 'Parameter lists differ'), an
  instance method named through its class to a method pointer (E2010's 'Procedure'), then their types (E2010). A
  reference to type takes a method and a routine alike and reports every other difference as E2010. A routine's name is
  never its call there, a function's of the type's result too; with parentheses it is. A routine's address is an untyped
  Pointer, which a plain procedural type takes and a method pointer does not. What stays legal: each routine of the
  type's signature, a class method for a method pointer, a static class method for a plain type, any method or routine
  of its signature for a reference to type, the overload that fits. Written for these checks. }

type
  TProc0 = procedure;
  TProcI = procedure(X: Integer);
  TFuncI = function: Integer;
  TProcStd = procedure(X: Integer); stdcall;
  TProcW = procedure(X: Integer); winapi;
  TProcSafe = procedure(X: Integer); safecall;
  TMeth = procedure(X: Integer) of object;
  TFuncM = function: Integer of object;
  TRef = reference to procedure(X: Integer);
  TRefF = reference to function: Integer;

  TFoo = class
    procedure M(X: Integer);
    procedure M0;
    procedure MS(X: string);
    procedure MVar(var X: Integer);
    procedure MStd(X: Integer); stdcall;
    class procedure CM(X: Integer);
    class procedure SM(X: Integer); static;
  end;

procedure P0; begin end;
procedure PI(X: Integer); begin end;
procedure PS(X: string); begin end;
procedure PVar(var X: Integer); begin end;
procedure PConst(const X: Integer); begin end;
procedure POut(out X: Integer); begin end;
procedure PStd(X: Integer); stdcall; begin end;
procedure PCdecl(X: Integer); cdecl; begin end;
procedure PDef(X: Integer; Y: Integer = 0); begin end;
function FI: Integer; begin Result := 1; end;
function FS: string; begin Result := ''; end;
function FStd: Integer; stdcall; begin Result := 0; end;
function GetP: TProcI; begin Result := PI; end;
function GetR: TRef; begin Result := PI; end;
procedure OvA(X: string); overload; begin end;
procedure OvA(X: Double); overload; begin end;
procedure OvB(X: string); overload; begin end;
procedure OvB(X: Integer); overload; begin end;

procedure TFoo.M(X: Integer); begin end;
procedure TFoo.M0; begin end;
procedure TFoo.MS(X: string); begin end;
procedure TFoo.MVar(var X: Integer); begin end;
procedure TFoo.MStd(X: Integer); begin end;
class procedure TFoo.CM(X: Integer); begin end;
class procedure TFoo.SM(X: Integer); begin end;

procedure Take(P: TProcI); begin end;
procedure TakeM(P: TMeth); begin end;
procedure TakeR(R: TRef); begin end;
procedure TakeStd(P: TProcStd); begin end;
procedure Over(P: TProcI); overload; begin end;
procedure Over(M: TMeth); overload; begin end;

const
  C1: TMeth = TFoo.M;
  C2: TMeth = TFoo.CM;
  C3: TProcI = TFoo.CM;
  C4: TProcStd = PI;
  C5: TProcStd = PStd;
  C6: TProcI = PS;
  C7: TProcI = TFoo.SM;

var
  A0: TProc0;
  AI: TProcI;
  AF: TFuncI;
  AStd: TProcStd;
  AW: TProcW;
  ASafe: TProcSafe;
  AM: TMeth;
  AFM: TFuncM;
  R: TRef;
  RF: TRefF;
  O: TFoo;
begin
  O := TFoo.Create;
  // Plain procedural types.
  AI := PS;
  AI := PVar;
  AI := PConst;
  AI := POut;
  AI := PStd;
  AI := PCdecl;
  AStd := PI;
  AW := PStd;
  AW := PI;
  ASafe := PStd;
  AI := P0;
  A0 := PI;
  AI := PDef;
  AF := FS;
  AF := P0;
  A0 := FI;
  AF := FStd;
  AI := O.M;
  AI := TFoo.M;
  AI := TFoo.CM;
  AI := TFoo.SM;
  AI := PI;
  AI := OvA;
  AI := OvB;
  // Method pointers.
  AM := PI;
  AM := TFoo.SM;
  AM := TFoo.M;
  AM := TFoo.CM;
  AM := O.M;
  AM := O.MS;
  AM := O.MVar;
  AM := O.MStd;
  AFM := O.M0;
  // Reference to types.
  R := P0;
  R := PVar;
  R := PStd;
  R := FI;
  R := O.MS;
  R := O.MStd;
  R := PI;
  R := O.M;
  R := TFoo.CM;
  R := TFoo.SM;
  RF := FS;
  RF := FI;
  // Arguments.
  Take(PS);
  Take(PStd);
  Take(O.M);
  Take(TFoo.CM);
  TakeM(PI);
  TakeM(O.MS);
  TakeM(TFoo.M);
  TakeM(TFoo.CM);
  TakeR(PS);
  TakeR(O.MS);
  TakeR(O.M);
  TakeStd(PI);
  TakeStd(PStd);
  Over(PS);
  Over(PI);
  Over(O.M);
  // Addresses.
  AI := @PS;
  AM := @PS;
  TakeStd(@PI);
  TakeM(@PI);
  // Never the call.
  AI := GetP;
  Take(GetP);
  R := GetR;
  TakeR(GetR);
  AI := GetP();
  Take(GetP());
  R := GetR();
end.
