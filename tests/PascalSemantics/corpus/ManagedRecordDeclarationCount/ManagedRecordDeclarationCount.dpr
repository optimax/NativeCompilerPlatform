program ManagedRecordDeclarationCount;

{ dcc64 37.0's count of the errors of a custom managed record's declarations, toward E2226 at the 101st (TO-DO-PAS
  "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and
  Absolute Variables, as dcc64", its probes): a thread variable declared absolute two (E2190, E2634 left out), one given
  a value two (E2632, E2194 left out), two variables given one value two (E2632, E2196 left out), so that the typed
  constant after them is the 101st, E2226. }

type
  TR = record
    V: Integer;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
  end;

class operator TR.Initialize(out R: TR);
begin
  R.V := 0;
end;

class operator TR.Finalize(var R: TR);
begin
end;

var
  B: TR;

threadvar
  T1: TR absolute B;
  T2: TR absolute B;
  T3: TR absolute B;
  T4: TR absolute B;
  T5: TR absolute B;
  T6: TR absolute B;
  T7: TR absolute B;
  T8: TR absolute B;
  T9: TR absolute B;
  T10: TR absolute B;
  T11: TR absolute B;
  T12: TR absolute B;
  T13: TR absolute B;
  T14: TR absolute B;
  T15: TR absolute B;
  T16: TR absolute B;
  T17: TR absolute B;
  T18: TR absolute B;
  T19: TR absolute B;
  T20: TR absolute B;
  U1: TR = (V: 1);
  U2: TR = (V: 1);
  U3: TR = (V: 1);
  U4: TR = (V: 1);
  U5: TR = (V: 1);
  U6: TR = (V: 1);
  U7: TR = (V: 1);
  U8: TR = (V: 1);
  U9: TR = (V: 1);
  U10: TR = (V: 1);

var
  V1, W1: TR = (V: 1);
  V2, W2: TR = (V: 1);
  V3, W3: TR = (V: 1);
  V4, W4: TR = (V: 1);
  V5, W5: TR = (V: 1);
  V6, W6: TR = (V: 1);
  V7, W7: TR = (V: 1);
  V8, W8: TR = (V: 1);
  V9, W9: TR = (V: 1);
  V10, W10: TR = (V: 1);
  V11, W11: TR = (V: 1);
  V12, W12: TR = (V: 1);
  V13, W13: TR = (V: 1);
  V14, W14: TR = (V: 1);
  V15, W15: TR = (V: 1);
  V16, W16: TR = (V: 1);
  V17, W17: TR = (V: 1);
  V18, W18: TR = (V: 1);
  V19, W19: TR = (V: 1);
  V20, W20: TR = (V: 1);

const
  K: TR = (V: 1);
  L: TR = (V: 2);

begin
end.
