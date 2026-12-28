program InterlockedClassExchange;
{ System.SyncObjs' TInterlocked.Exchange of a class T, as dcc64 37.0's (TO-DO-PAS "Native Pascal: TInterlocked.Exchange<T:
  class>"): two variables of one class give T, the old object the result and the new one stored; with T written, nil
  stored; a TObject target takes TObject's overload, of an object of any class. In a routine and in the main block, the old
  objects freed. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.Classes, System.SyncObjs;

procedure Run;
var
  L1, L2, Old: TList;
begin
  L1 := TList.Create;
  L2 := TList.Create;
  L1.Add(nil);
  Old := TInterlocked.Exchange(L1, L2);
  WriteLn('exchanged ', Old.Count, ' ', L1.Count, ' ', L1 = L2);
  Old.Free;
  Old := TInterlocked.Exchange<TList>(L1, nil);
  WriteLn('nil stored ', Old = L2, ' ', L1 = nil);
  Old.Free;
end;

var
  S, T, Was: TStringList;
  O, Before: TObject;

begin
  Run;
  S := TStringList.Create;
  T := TStringList.Create;
  S.Add('s');
  T.Add('t');
  T.Add('u');
  Was := TInterlocked.Exchange(S, T);
  WriteLn('strings ', Was[0], ' ', S.Count, ' ', S[1]);
  O := nil;
  Before := TInterlocked.Exchange(O, Was);
  WriteLn('object ', Before = nil, ' ', O = Was, ' ', O.ClassName);
  Before := TInterlocked.Exchange(O, nil);
  WriteLn('object nil ', Before = Was, ' ', O = nil);
  Was.Free;
  T.Free;
end.

(* Output:
exchanged 1 0 TRUE
nil stored TRUE TRUE
strings s 2 u
object TRUE TRUE TStringList
object nil TRUE TRUE
*)
