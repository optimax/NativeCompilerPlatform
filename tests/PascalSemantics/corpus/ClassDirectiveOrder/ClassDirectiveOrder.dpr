program ClassDirectiveOrder;
{ A class's, a record's and a helper's method directives, which dcc64 37.0 takes in an order only, as an old-style object
  type's (TO-DO-PAS "Native Pascal: Class Method Directives Taken Only in dcc64's Order"), on its lines and with its
  codes. Each has a rank: reintroduce 1, overload 2, virtual, dynamic, override and message 3, static, inline, a calling
  convention and a hint 4, abstract 5, final 6; a directive is taken above the rank of the one before it, or of rank 4
  after one of rank 4; varargs, assembler, far, near, local, external and forward never. The first one it does not take
  begins a field after the method in its reading (E2169 there, E2599 in a helper), the directives before it the
  method's, so that a field after it joins that field; E2029 follows at its semicolon or argument where that is more than
  10 columns after it (',' or ':' expected, 'END' expected in a helper). A record's virtual, dynamic or message is E2379
  where it would be taken, its directives ending there: the next one begins a field without E2169, inline and library
  taken silently. A helper's field is E2599 and 'END' expected at its semicolon, more than 10 columns after its name.
  TTaken's methods take every directive in dcc64's order. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = class
    procedure O1; virtual;
    procedure O2; virtual;
    procedure O3; virtual;
  end;

  TOrder = class(TBase)
    procedure M1; virtual; overload;
    X1: Integer;
    procedure M2; dynamic; reintroduce;
    X2: Integer;
    procedure O1; override; virtual;
    X3: Integer;
    procedure M4; stdcall; dynamic;
    X4: Integer;
    procedure M5; deprecated; virtual;
    X5: Integer;
    procedure M6; inline; override;
    X6: Integer;
    class procedure M7; static; overload;
    X7: Integer;
    procedure M8; cdecl; overload;
    X8: Integer;
    procedure M9; overload; reintroduce;
    X9: Integer;
    procedure M10; virtual; abstract; stdcall;
    X10: Integer;
    procedure M11; virtual; final; abstract;
    X11: Integer;
    procedure M12; varargs;
    X12: Integer;
    procedure M13; external;
    X13: Integer;
    procedure M14; virtual; assembler;
    X14: Integer;
    procedure O2; override; message 5;
    X15: Integer;
    procedure M16(var A); message 5; dynamic;
    X16: Integer;
    procedure M17; virtual; abstract;
      virtual;
    X17: Integer;
    procedure M18; virtual;
      reintroduce;
    X18: Integer;
  end;

  TTaken = class(TBase)
    procedure T1; reintroduce; overload; virtual; stdcall; abstract;
    procedure T2; overload; dynamic; cdecl; deprecated; abstract;
    procedure O3; override; register; final;
    procedure T3; reintroduce; stdcall; inline; platform; experimental;
    class procedure T4; static; inline; safecall;
    procedure T5(var A); overload; message 6; stdcall;
  end;

  TRec = record
    procedure R1; overload; reintroduce;
    Y1: Integer;
    procedure R2; inline; overload;
    Y2: Integer;
    procedure R3; virtual;
    Y3: Integer;
    procedure R4; dynamic; stdcall;
    Y4: Integer;
    procedure R5(var A); message 5; inline;
    Y5: Integer;
    procedure R6; stdcall; virtual;
    Y6: Integer;
    procedure R7; forward;
    Y7: Integer;
    procedure R8; overload; inline; cdecl; deprecated;
  end;

  THelper = class helper for TBase
    procedure H1; virtual; overload;
    Z1: Integer;
    procedure H2; stdcall; reintroduce;
    Z2: Integer;
    procedure H3; inline; near;
    Z3: Integer;
    procedure H4; overload; dynamic; stdcall;
  end;

procedure TBase.O1; begin end;
procedure TBase.O2; begin end;
procedure TBase.O3; begin end;

procedure TOrder.M1; begin end;
procedure TOrder.M2; begin end;
procedure TOrder.O1; begin end;
procedure TOrder.M4; begin end;
procedure TOrder.M5; begin end;
procedure TOrder.M6; begin end;
class procedure TOrder.M7; begin end;
procedure TOrder.M8; begin end;
procedure TOrder.M9; begin end;
procedure TOrder.M12; begin end;
procedure TOrder.M13; begin end;
procedure TOrder.M14; begin end;
procedure TOrder.O2; begin end;
procedure TOrder.M16(var A); begin end;
procedure TOrder.M18; begin end;

procedure TTaken.O3; begin end;
procedure TTaken.T3; begin end;
class procedure TTaken.T4; begin end;
procedure TTaken.T5(var A); begin end;

procedure TRec.R1; begin end;
procedure TRec.R2; begin end;
procedure TRec.R3; begin end;
procedure TRec.R4; begin end;
procedure TRec.R5(var A); begin end;
procedure TRec.R6; begin end;
procedure TRec.R7; begin end;
procedure TRec.R8; begin end;

procedure THelper.H1; begin end;
procedure THelper.H2; begin end;
procedure THelper.H3; begin end;
procedure THelper.H4; begin end;

begin
end.
