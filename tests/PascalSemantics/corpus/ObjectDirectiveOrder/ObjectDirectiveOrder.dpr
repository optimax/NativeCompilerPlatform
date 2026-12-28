program ObjectDirectiveOrder;
{ An old-style object type's method directives, which dcc64 37.0 takes in an order only (TO-DO-PAS "Native Pascal: Object
  Method Directives Taken Only in dcc64's Order"), on its lines and with its codes. Each has a rank: reintroduce 1,
  overload 2, virtual and message 3, static, inline, a calling convention and a hint 4, abstract 5, final 6; a directive
  is taken above the rank of the one before it, or of rank 4 after one of rank 4. The first one it does not take begins a
  field after the method in its reading (E2169 there), the directives before it the method's, so that a field after it
  joins that field: overload, reintroduce, message or a second virtual after virtual, virtual after a calling convention,
  a hint, inline or abstract, overload after static, reintroduce after overload or after itself, a calling convention
  after abstract, abstract after final. TTaken's methods take every directive in dcc64's order. That reading's E2029 ','
  or ':' expected but ';' found follows at the semicolon after the field's name more than 10 columns after it, after
  reintroduce (TO-DO-PAS "Native Pascal: Class Method Directives Taken Only in dcc64's Order"). Written for these checks. }

{$APPTYPE CONSOLE}

type
  TOrder = object
    procedure M1; virtual; overload;
    X1: Integer;
    procedure M2; virtual; reintroduce;
    X2: Integer;
    procedure M3(var A); virtual; message 5;
    X3: Integer;
    procedure M4; virtual; virtual;
    X4: Integer;
    procedure M5; virtual 3; virtual 4;
    X5: Integer;
    procedure M6; stdcall; virtual;
    X6: Integer;
    procedure M7; deprecated; virtual;
    X7: Integer;
    procedure M8; inline; virtual;
    X8: Integer;
    procedure M9; virtual;
      abstract;
      virtual;
    X9: Integer;
    procedure M10; static; overload;
    X10: Integer;
    procedure M11; overload; reintroduce;
    X11: Integer;
    procedure M12; reintroduce; reintroduce;
    X12: Integer;
    procedure M13; virtual; abstract; stdcall;
    X13: Integer;
    procedure M14; virtual; final; abstract;
    X14: Integer;
  end;

  TTaken = object
    procedure T1; reintroduce; overload; virtual; stdcall; abstract;
    procedure T2; overload; virtual 4; cdecl; deprecated; abstract;
    procedure T3; reintroduce; stdcall; inline; platform; experimental;
    procedure T4; virtual; register; safecall; final;
  end;

procedure TOrder.M1; begin end;
procedure TOrder.M2; begin end;
procedure TOrder.M3(var A); begin end;
procedure TOrder.M4; begin end;
procedure TOrder.M5; begin end;
procedure TOrder.M6; begin end;
procedure TOrder.M7; begin end;
procedure TOrder.M8; begin end;
procedure TOrder.M11; begin end;
procedure TOrder.M12; begin end;
procedure TOrder.M14; begin end;

procedure TTaken.T3; begin end;
procedure TTaken.T4; begin end;

begin
end.
