program RecordNestedRoutines;
{ Routines nested in records' methods (TO-DO-PAS "Native Pascal: Fields of a Record in Nested Routines"): fields of
  every kind read and written, methods and a property used, Self named, beside the nested routine's own parameters and
  the method's parameters and locals; in a constructor, two levels deep, and a nested routine calling another; on a
  record that is a variable, a var parameter, a pointer's target, an array's element and another record's field, each
  changed in place, and a value parameter, a copy whose changes stay its own; a static class method's and an operator's
  nested routines; a helper's of Integer, whose Self is the integer. A generic record's method nests none, E2570 as dcc64
  37.0 reports it (the corpus's GenericLocalRoutines). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TAccount = record
  private
    FHistory: string;
    function GetDoubled: Integer;
  public
    Name: string;
    Balance: Integer;
    class var Opened: Integer;
    constructor Create(const AName: string; ABalance: Integer);
    procedure Deposit(Amount: Integer);
    procedure Apply(const Amounts: array of Integer);
    function Describe: string;
    function Twice: TAccount;
    class function Total(const Accounts: array of TAccount): Integer; static;
    property Doubled: Integer read GetDoubled;
  end;

  TVec2 = record
    X, Y: Integer;
    class function Make(AX, AY: Integer): TVec2; static;
    class operator Add(const A, B: TVec2): TVec2;
  end;

  THolder = record
    Account: TAccount;
  end;

  TPair<T> = record
    First, Second: T;
    function Swapped: TPair<T>;
  end;

  TIntegerHelper = record helper for Integer
    function Times(N: Integer): Integer;
  end;

constructor TAccount.Create(const AName: string; ABalance: Integer);

  procedure Log(const Text: string);
  begin
    FHistory := FHistory + Text + ';';
  end;

begin
  Name := AName;
  Balance := 0;
  FHistory := '';
  Log('open ' + AName);
  Deposit(ABalance);
  Inc(Opened);
end;

function TAccount.GetDoubled: Integer;
begin
  Result := Balance * 2;
end;

procedure TAccount.Deposit(Amount: Integer);

  procedure Note;
  begin
    FHistory := FHistory + IntToStr(Amount) + ';';
    Balance := Balance + Amount;
  end;

begin
  Note;
end;

procedure TAccount.Apply(const Amounts: array of Integer);
var
  I, Count: Integer;

  procedure Each(Amount: Integer);

    procedure Inner;
    begin
      Deposit(Amount);
      Inc(Count);
    end;

  begin
    if Amount <> 0 then
      Inner;
  end;

begin
  Count := 0;
  for I := 0 to High(Amounts) do
    Each(Amounts[I]);
  FHistory := FHistory + 'applied ' + IntToStr(Count) + ';';
end;

function TAccount.Describe: string;

  function Line: string;
  begin
    Result := Self.Name + ' ' + IntToStr(Balance) + ' ' + IntToStr(Doubled) + ' [' + FHistory + ']';
  end;

begin
  Result := Line;
end;

function TAccount.Twice: TAccount;

  function Duplicate: TAccount;
  begin
    Result := Self;
    Result.Balance := Result.Balance * 2;
  end;

begin
  Result := Duplicate;
end;

class function TAccount.Total(const Accounts: array of TAccount): Integer;
var
  Sum, I: Integer;

  procedure Accumulate(const Account: TAccount);
  begin
    Inc(Sum, Account.Balance + Opened * 0);
  end;

begin
  Sum := 0;
  for I := 0 to High(Accounts) do
    Accumulate(Accounts[I]);
  Result := Sum;
end;

class function TVec2.Make(AX, AY: Integer): TVec2;

  procedure SetBoth;
  begin
    Result.X := AX;
    Result.Y := AY;
  end;

begin
  SetBoth;
end;

class operator TVec2.Add(const A, B: TVec2): TVec2;

  function Sum(P, Q: Integer): Integer;
  begin
    Result := P + Q;
  end;

  procedure Fill;
  begin
    Result.X := Sum(A.X, B.X);
    Result.Y := Sum(A.Y, B.Y);
  end;

begin
  Fill;
end;

function TPair<T>.Swapped: TPair<T>;
begin
  Result.First := Second;
  Result.Second := First;
end;

function TIntegerHelper.Times(N: Integer): Integer;
var
  Total, I: Integer;

  procedure AddSelf;
  begin
    Inc(Total, Self);
  end;

begin
  Total := 0;
  for I := 1 to N do
    AddSelf;
  Result := Total;
end;

procedure Bump(var Account: TAccount);
begin
  Account.Deposit(5);
end;

procedure Spend(Account: TAccount);
begin
  Account.Deposit(-100);
  WriteLn(Account.Describe);
end;

var
  A, B: TAccount;
  P: ^TAccount;
  Accounts: array of TAccount;
  Holder: THolder;
  V: TVec2;
  Pair: TPair<Integer>;
  Letters: TPair<Char>;
  N: Integer;

begin
  A := TAccount.Create('a', 10);
  WriteLn(A.Describe);
  A.Apply([1, 0, 2]);
  WriteLn(A.Describe);
  B.Create('b', 3);
  Bump(B);
  WriteLn(B.Describe);
  P := @B;
  P^.Deposit(1);
  P.Deposit(1);
  WriteLn(B.Balance);
  SetLength(Accounts, 2);
  Accounts[0] := A;
  Accounts[1] := TAccount.Create('c', 0);
  Accounts[1].Deposit(7);
  WriteLn(Accounts[1].Describe, ' ', Accounts[0].Balance);
  Holder.Account := TAccount.Create('d', 1);
  Holder.Account.Apply([4]);
  WriteLn(Holder.Account.Describe);
  Spend(A);
  WriteLn(A.Balance);
  WriteLn(A.Twice.Balance, ' ', A.Balance);
  WriteLn(TAccount.Total([A, B]), ' ', TAccount.Opened);
  V := TVec2.Make(1, 2) + TVec2.Make(3, 4);
  WriteLn(V.X, ' ', V.Y);
  Pair.First := 1;
  Pair.Second := 2;
  Pair := Pair.Swapped;
  Letters.First := 'x';
  Letters.Second := 'y';
  Letters := Letters.Swapped;
  WriteLn(Pair.First, ' ', Pair.Second, ' ', Letters.First, Letters.Second);
  N := 7;
  WriteLn(N.Times(3), ' ', N);
end.

(* Output:
a 10 20 [open a;10;]
a 13 26 [open a;10;1;2;applied 2;]
b 8 16 [open b;3;5;]
10
c 7 14 [open c;0;7;] 13
d 5 10 [open d;1;4;applied 1;]
a -87 -174 [open a;10;1;2;applied 2;-100;]
13
26 13
23 4
4 6
2 1 yx
21 7
*)
