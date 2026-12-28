program InterlockedExchangeArguments;
{ System.SyncObjs' TInterlocked.Exchange of a class T beside its overloads, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: TInterlocked.Exchange<T: class>"): nil beside a class's variable, an ancestor's or a descendant's object beside
  another class's variable, E2532 at the call; two variables of one class, T written beside nil, a TObject target, a
  pointer and an integer are taken. }

{$APPTYPE CONSOLE}

uses
  System.Classes, System.SyncObjs;

var
  L, L1, L2: TList;
  S: TStringList;
  O: TObject;
  P: Pointer;
  I: Integer;

begin
  L := nil;
  L1 := nil;
  L2 := nil;
  S := nil;
  O := nil;
  P := nil;
  I := 0;
  TInterlocked.Exchange(L, nil);
  TInterlocked.Exchange(L1, L2);
  TInterlocked.Exchange<TList>(L1, nil);
  TInterlocked.Exchange(O, L1);
  TInterlocked.Exchange(L1, O);
  TInterlocked.Exchange(L1, S);
  TInterlocked.Exchange(O, nil);
  TInterlocked.Exchange(P, nil);
  TInterlocked.Exchange(I, 5);
  TInterlocked.Exchange(S, nil);
end.
