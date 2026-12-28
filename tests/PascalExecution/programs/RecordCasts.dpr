program RecordCasts;

{ A record read and written as another record of its size (TO-DO-PAS "Native Pascal: A Record Cast to Another Record of
  Its Size"): Winapi.Messages' TMessage as a TWMKey or a TWMSize, as the VCL's window procedures cast their messages, as a
  value (a field read, the whole record passed and copied) and as a place (a field written, the whole cast assigned, a var
  argument, a with statement), through a var parameter, a const one, an untyped one (TMessage(Message).Result := 0 in a
  DefaultHandler) and an object's field; records of this program's own of one size, cast where they are a field of a
  record, an element of a static and a dynamic array and a pointer's record; a record cast to its own type, a string field
  too; and a class operator Explicit, which converts in place of the bits, as dcc64 converts. Its expected output is
  dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, Winapi.Windows, Winapi.Messages;

type
  TPair = record
    A, B: Integer;
  end;
  PPair = ^TPair;

  TQuad = record
    W0, W1, W2, W3: Word;
  end;

  TOctet = packed record
    B: array[0..7] of Byte;
  end;

  THolder = record
    Tag: Byte;
    Inner: TPair;
  end;

  TNamed = record
    Name: string;
    Count: Integer;
  end;

  TSwapped = record
    Lo, Hi: Integer;
    class operator Explicit(const P: TPair): TSwapped;
  end;

  TWindow = class
    Last: TMessage;
    Log: string;
    procedure WndProc(var Message: TMessage);
    procedure WMChar(var Message: TWMChar); message WM_CHAR;
    procedure DefaultHandler(var Message); override;
  end;

class operator TSwapped.Explicit(const P: TPair): TSwapped;
begin
  Result.Lo := P.B;
  Result.Hi := P.A;
end;

procedure TWindow.WndProc(var Message: TMessage);
begin
  case Message.Msg of
    WM_KEYDOWN:
      with TWMKey(Message) do
      begin
        Log := Log + 'keydown ' + IntToStr(CharCode) + ' ' + IntToHex(KeyData, 8) + '; ';
        Result := 1;
      end;
    WM_SIZE:
      begin
        Log := Log + 'size ' + IntToStr(TWMSize(Message).Width) + 'x' + IntToStr(TWMSize(Message).Height) + '; ';
        TWMSize(Message).Result := 2;
      end;
  else
    Dispatch(Message);
  end;
  Last := Message;
end;

procedure TWindow.WMChar(var Message: TWMChar);
begin
  Log := Log + 'char ' + Char(Message.CharCode) + '; ';
  Message.Result := 3;
end;

procedure TWindow.DefaultHandler(var Message);
begin
  Log := Log + 'default ' + IntToStr(TMessage(Message).Msg) + ' ' + IntToStr(TWMKey(Message).CharCode) + '; ';
  TMessage(Message).Result := -1;
  TWMKey(Message).KeyData := 7;
end;

procedure ShowKey(const K: TWMKey);
begin
  Writeln('key ', K.Msg, ' ', K.CharCode, ' ', K.KeyData, ' ', K.Result);
end;

procedure SetResult(var K: TWMKey);
begin
  K.Result := 77;
end;

function KeyOf(const M: TMessage): TWMKey;
begin
  Result := TWMKey(M);
end;

procedure ThroughVar(var M: TMessage);
begin
  TWMKey(M).CharCode := 66;
  Writeln('through var ', M.WParam, ' ', TWMKey(M).CharCode);
end;

procedure ThroughConst(const M: TMessage);
begin
  if TWMKey(M).CharCode = 66 then
    Writeln('through const ', TWMKey(M).KeyData);
end;

procedure ReadUntyped(const Data);
begin
  Writeln('untyped const ', TPair(Data).A, ' ', TQuad(Data).W1);
end;

procedure Bump(var Data);
begin
  Inc(TPair(Data).A);
  TQuad(Data).W3 := 1;
end;

procedure Exchange(var Q: TQuad);
var
  W: Word;
begin
  W := Q.W0;
  Q.W0 := Q.W3;
  Q.W3 := W;
end;

var
  M: TMessage;
  K: TWMKey;
  W: TWindow;
  P: TPair;
  Q: TQuad;
  H: THolder;
  Arr: array[0..2] of TPair;
  Dyn: array of TPair;
  PP: PPair;
  N, N2: TNamed;
  S: TSwapped;
begin
  Writeln(SizeOf(TMessage), ' ', SizeOf(TWMKey), ' ', SizeOf(TWMSize), ' ', SizeOf(TPair), ' ', SizeOf(TQuad), ' ', SizeOf(TOctet));

  { TMessage as a TWMKey: a value }
  M.Msg := WM_KEYDOWN;
  M.WParam := 65;
  M.LParam := $1E0001;
  M.Result := 0;
  Writeln('read ', TWMKey(M).CharCode, ' ', TWMKey(M).KeyData);
  ShowKey(TWMKey(M));
  K := TWMKey(M);
  Writeln('copied ', K.CharCode, ' ', KeyOf(M).KeyData);

  { as a place }
  TWMKey(M).Result := 1;
  Writeln('result ', M.Result);
  TWMKey(M).CharCode := 67;
  Writeln('wparam ', M.WParam);
  K.CharCode := 68;
  TWMKey(M) := K;
  Writeln('whole ', M.WParam);
  M.WParam := 69;
  TMessage(K) := M;
  Writeln('whole back ', K.CharCode);
  SetResult(TWMKey(M));
  Writeln('var argument ', M.Result);
  with TWMKey(M) do
    KeyData := $2F0001;
  Writeln('with ', M.LParam);
  ThroughVar(M);
  ThroughConst(M);

  { a window procedure's messages }
  W := TWindow.Create;
  M.Msg := WM_KEYDOWN;
  M.WParam := VK_RETURN;
  M.LParam := $1C0001;
  M.Result := 0;
  W.WndProc(M);
  Writeln('keydown ', M.Result);
  M.Msg := WM_SIZE;
  M.WParam := SIZE_RESTORED;
  M.LParam := 480 shl 16 or 640;
  W.WndProc(M);
  Writeln('size ', M.Result);
  M.Msg := WM_CHAR;
  M.WParam := Ord('x');
  M.LParam := 0;
  W.WndProc(M);
  Writeln('char ', M.Result);
  M.Msg := WM_USER + 1;
  M.WParam := 5;
  W.WndProc(M);
  Writeln('default ', M.Result, ' ', M.LParam);
  Writeln(Trim(W.Log));
  Writeln('last ', TWMKey(W.Last).Msg, ' ', TWMKey(W.Last).CharCode);
  TWMKey(W.Last).Result := 9;
  Writeln('last result ', W.Last.Result);
  W.Free;

  { records of one size }
  P.A := $00020001;
  P.B := $00040003;
  Q := TQuad(P);
  Writeln('quad ', Q.W0, ' ', Q.W1, ' ', Q.W2, ' ', Q.W3);
  Writeln('octet ', TOctet(P).B[0], ' ', TOctet(P).B[2], ' ', TOctet(P).B[4], ' ', TOctet(P).B[6]);
  TQuad(P).W3 := 9;
  TOctet(P).B[0] := $FF;
  Writeln('pair ', P.A, ' ', P.B);
  Exchange(TQuad(P));
  Writeln('exchanged ', P.A, ' ', P.B);
  TPair(Q) := P;
  Writeln('whole ', Q.W0, ' ', Q.W3);
  with TQuad(P) do
  begin
    W0 := 1;
    W2 := 2;
  end;
  Writeln('with ', P.A, ' ', P.B);
  ReadUntyped(P);
  Bump(P);
  Writeln('bumped ', P.A, ' ', P.B);
  Bump(TPair(Q));
  Writeln('bumped quad ', Q.W0, ' ', Q.W3);

  { a field of a record, elements of arrays, a pointer's record }
  P.A := $00020001;
  P.B := $00040003;
  H.Tag := 1;
  H.Inner := P;
  TQuad(H.Inner).W0 := 7;
  Arr[1] := P;
  TQuad(Arr[1]).W1 := 8;
  SetLength(Dyn, 2);
  Dyn[1] := P;
  TQuad(Dyn[1]).W2 := 6;
  PP := @Arr[2];
  PP^ := P;
  TQuad(PP^).W3 := 5;
  Writeln('places ', H.Inner.A, ' ', Arr[1].A, ' ', Dyn[1].B, ' ', Arr[2].B, ' ', TQuad(Arr[1]).W1, ' ', TQuad(Dyn[1]).W2);

  { a record cast to its own type }
  TPair(P).A := 11;
  Writeln('self ', TPair(P).A, ' ', TPair(P).B);
  N.Name := 'first';
  N.Count := 1;
  TNamed(N).Name := 'second';
  TNamed(N).Count := 2;
  N2 := TNamed(N);
  Writeln('named ', N2.Name, ' ', N2.Count);

  { a class operator converts, not the bits }
  S := TSwapped(P);
  Writeln('operator ', S.Lo, ' ', S.Hi, ' ', TSwapped(P).Lo);
end.

(* Output:
32 32 32 8 8 8
read 65 1966081
key 256 65 1966081 0
copied 65 1966081
result 1
wparam 67
whole 68
whole back 69
var argument 77
with 3080193
through var 66 66
through const 3080193
keydown 1
size 2
char 3
default -1 7
keydown 13 001C0001; size 640x480; char x; default 1025 5;
last 1025 5
last result 9
quad 1 2 3 4
octet 1 2 3 4
pair 131327 589827
exchanged 131081 16711683
whole 9 255
with 131073 16711682
untyped const 131073 2
bumped 131074 65538
bumped quad 10 1
places 131079 524289 262150 327683 8 6
self 11 262147
named second 2
operator 262147 11 262147
*)
