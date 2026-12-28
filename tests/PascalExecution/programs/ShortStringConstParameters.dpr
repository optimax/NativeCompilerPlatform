program ShortStringConstParameters;

{ A const short string parameter as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: A string[N] Given to a const
  ShortString"): a const ShortString is the caller's variable, a shorter short string's too, which sees a change made
  to it during the call, and copies of it read its length and characters; a const string[N] of N below 255 is a
  copy of its own, which does not. }

{$APPTYPE CONSOLE}

type
  TName = string[10];

var
  Expected: Pointer;
  ChangedName: TName;

procedure P(const S: ShortString);
begin
  WriteLn('same ', Pointer(@S) = Expected, ' ', S, ' ', Length(S));
end;

procedure Q(S: ShortString);
begin
  WriteLn('value same ', Pointer(@S) = Expected, ' ', S);
end;

procedure Copied(const S: ShortString);
var
  C: ShortString;
begin
  C := S;
  WriteLn('copied ', C, ' ', Length(C));
end;

type
  TGetter = reference to function: ShortString;

function Captured(const S: ShortString): TGetter;
begin
  Result := function: ShortString
    begin
      Result := S;
    end;
end;

procedure T(const S: TName);
begin
  WriteLn('own type same ', Pointer(@S) = Expected, ' ', S);
end;

procedure Changed(const S: TName);
begin
  ChangedName := 'changed';
  WriteLn('reads ', S);
end;

procedure ChangedShort(const S: ShortString);
begin
  ChangedName := 'changed';
  WriteLn('short reads ', S);
end;

var
  N: string[10];
  Full: ShortString;
  W: string[20];
begin
  N := 'ten';
  Expected := @N;
  P(N);
  Q(N);
  T(N);
  Copied(N);
  WriteLn('captured ', Captured(N)());
  Full := 'full';
  Expected := @Full;
  P(Full);
  W := 'twenty';
  Expected := @W;
  P(W);
  T(W);
  ChangedName := 'g';
  Changed(ChangedName);
  ChangedName := 'g';
  ChangedShort(ChangedName);
end.

(* Output:
same TRUE ten 3
value same FALSE ten
own type same FALSE ten
copied ten 3
captured ten
same TRUE full 4
same TRUE twenty 6
own type same FALSE twenty
reads g
short reads changed
*)
