program CallLineErrors;

{ The lines of a call's errors where the call goes on over several lines (TO-DO-PAS "Native Pascal: Diagnostics' Lines in
  a Call Over Several Lines"), as dcc64 37.0 reports them: an argument's error (E2010, E2197, E2008, E2054, E2064, E2036,
  W1012) on the line of the token after the argument, its comma or the closing parenthesis; a call's own (E2035, E2250,
  E2251) and a typecast's (E2089) on the line of the closing parenthesis; an argument beyond the parameters (E2034) and
  Exit's value in a procedure (E2025) at the argument. Of routines, methods, constructors, inherited calls, procedural
  variables and System routines. Each error on dcc64's line; dcc64 warns W1058 beside Pos's E2250 (TO-DO-PAS "Native
  Pascal: Warnings W1057 and W1058"), npas not. }

{$APPTYPE CONSOLE}

type
  TSet = set of AnsiChar;
  TInts = array of Integer;
  TBase = class
    procedure M(A: Integer; B: string); virtual;
    constructor Create(A: Integer);
  end;
  TChild = class(TBase)
    procedure M(A: Integer; B: string); override;
  end;
  TProc2 = procedure(A: Integer; B: string);

procedure TBase.M(A: Integer; B: string); begin end;
constructor TBase.Create(A: Integer); begin end;

procedure TChild.M(A: Integer; B: string);
begin
  inherited M(1
    );
  inherited M('a'
    , 'b');
end;

procedure Two(A: Integer; B: string); begin end;
procedure Small(A: Byte); begin end;
procedure Ov(A: Integer); overload; begin end;
procedure Ov(A: string); overload; begin end;
procedure Amb(A: Integer; B: Double); overload; begin end;
procedure Amb(A: Double; B: Integer); overload; begin end;
procedure ByVar(var A: Integer); begin end;
function F2(A: Integer; B: string): Integer; begin Result := 0; end;
procedure Q; begin end;

function Fn: Integer;
begin
  Exit('a'
    );
end;

procedure InProc;
begin
  Exit(5
    );
end;

var
  O: TBase;
  P: TProc2;
  D: TInts;
  X: Integer;
  S: string;
  ST: TSet;
  B: Boolean;

begin
  Two(1,
    2);
  Two('a',
    'b');
  Two(
    'a', 'b');
  Two('a'
    , 'b');
  Two('a' +
    'b', 'c');
  Two(
    1
    ,
    2
    );
  Two(1
    );
  Two(
    1);
  Two(1,
    'b',
    3);
  Two(1, 'b', 3 +
    4);
  Ov(1.5
    );
  Ov(
    1.5);
  Ov(1.5,
    2
    );
  Amb(1, 2
    );
  Small(300
    );
  ByVar(5
    );
  O.M(1,
    2);
  O.M(1
    );
  O := TBase.Create('a'
    );
  O := TBase.Create(
    );
  P(1,
    2);
  P(1
    );
  X := F2(1
    ) + 1;
  X := F2(Two(1, 'a')
    , 'b');
  Two(1, Two(1
    , 'b'));
  D := TInts.Create(1, 'a'
    );
  WriteLn(Two(1, 'b')
    );
  WriteLn(1:5, Q
    );
  X := Length(1
    );
  X := Pos(Q
    , S);
  Inc(5
    );
  Include(ST, 1
    );
  B := Assigned(Q
    );
  X := High(Q
    );
  X := Integer(
    'abc');
  X := Integer('abc'
    );
  with O do
    M(
      );
  Two(1, 'b');
  X := F2(1, 'b');
end.
