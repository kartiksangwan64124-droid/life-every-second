using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Progression
{
    public sealed class EconomySystem
    {
        public float CashINR { get; private set; }
        public float BankSavingsINR { get; private set; }
        public float DebtINR { get; private set; }
        public float InflationMultiplier { get; private set; }
        public float MonthlyRentINR { get; private set; }
        public float TotalEarnedINR { get; private set; }
        public float TotalSpentINR { get; private set; }
        public List<string> Ledger { get; private set; }

        public event Action<float> OnBalanceChanged;

        public EconomySystem(float startingCashINR = 250f)
        {
            CashINR = startingCashINR;
            BankSavingsINR = 0f;
            DebtINR = 0f;
            InflationMultiplier = 1.0f;
            MonthlyRentINR = 0f; // Lives with parents until adult independence
            TotalEarnedINR = startingCashINR;
            TotalSpentINR = 0f;
            Ledger = new List<string>();
            Log("Starting pocket balance: Rs. " + ((int)startingCashINR));
        }

        public float NetWorthINR
        {
            get { return CashINR + BankSavingsINR - DebtINR; }
        }

        public float AdjustForInflation(float basePriceINR)
        {
            return (float)Math.Round(basePriceINR * InflationMultiplier, 1);
        }

        public void EarnMoney(float amountINR, string reason, bool toBank = false)
        {
            if (amountINR <= 0f) return;
            if (toBank) BankSavingsINR += amountINR;
            else CashINR += amountINR;

            TotalEarnedINR += amountINR;
            Log(string.Format("+Rs.{0:0} ({1})", amountINR, reason));
            if (OnBalanceChanged != null) OnBalanceChanged(CashINR);
        }

        public bool SpendMoney(float amountINR, string reason, bool allowBankFallback = true)
        {
            if (amountINR <= 0f) return true;
            if (CashINR >= amountINR)
            {
                CashINR -= amountINR;
            }
            else if (allowBankFallback && (CashINR + BankSavingsINR) >= amountINR)
            {
                float rem = amountINR - CashINR;
                CashINR = 0f;
                BankSavingsINR -= rem;
            }
            else
            {
                return false;
            }

            TotalSpentINR += amountINR;
            Log(string.Format("-Rs.{0:0} ({1})", amountINR, reason));
            if (OnBalanceChanged != null) OnBalanceChanged(CashINR);
            return true;
        }

        public void DepositToBank(float amountINR)
        {
            if (amountINR <= 0f || CashINR < amountINR) return;
            CashINR -= amountINR;
            BankSavingsINR += amountINR;
            Log(string.Format("Deposited Rs.{0:0} to Navjeevan Bank", amountINR));
            if (OnBalanceChanged != null) OnBalanceChanged(CashINR);
        }

        public void TakeLoan(float amountINR, string reason)
        {
            if (amountINR <= 0f) return;
            DebtINR += amountINR;
            CashINR += amountINR;
            Log(string.Format("Loan taken: +Rs.{0:0} ({1})", amountINR, reason));
            if (OnBalanceChanged != null) OnBalanceChanged(CashINR);
        }

        public bool RepayDebt(float amountINR)
        {
            if (amountINR <= 0f || DebtINR <= 0f) return false;
            float pay = amountINR > DebtINR ? DebtINR : amountINR;
            if (!SpendMoney(pay, "Loan repayment")) return false;
            DebtINR -= pay;
            return true;
        }

        public void ProcessMonthlyFinances(int ageYears)
        {
            // Adult living expenses kick in after age 22 if independent
            if (ageYears >= 22 && MonthlyRentINR <= 0f)
            {
                MonthlyRentINR = AdjustForInflation(6500f);
            }

            if (MonthlyRentINR > 0f)
            {
                float bills = MonthlyRentINR + AdjustForInflation(1200f);
                if (!SpendMoney(bills, "Monthly Rent & Utility Bills"))
                {
                    // Shortfall converts into debt
                    float shortfall = bills - (CashINR + BankSavingsINR);
                    if (shortfall > 0f)
                    {
                        CashINR = 0f;
                        BankSavingsINR = 0f;
                        DebtINR += shortfall;
                        Log(string.Format("Unpaid bills added Rs.{0:0} to Debt", shortfall));
                    }
                }
            }

            // Monthly bank interest (+0.4%) & debt interest (+1.1%)
            if (BankSavingsINR > 0f)
            {
                float interest = (float)Math.Round(BankSavingsINR * 0.004f, 1);
                BankSavingsINR += interest;
            }
            if (DebtINR > 0f)
            {
                DebtINR += (float)Math.Round(DebtINR * 0.011f, 1);
            }
        }

        public void ApplyAnnualInflation(float annualRate)
        {
            InflationMultiplier *= (1.0f + annualRate);
        }

        private void Log(string entry)
        {
            Ledger.Insert(0, entry);
            if (Ledger.Count > 25) Ledger.RemoveAt(Ledger.Count - 1);
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["cash"] = CashINR;
            d["bank"] = BankSavingsINR;
            d["debt"] = DebtINR;
            d["inflation"] = InflationMultiplier;
            d["rent"] = MonthlyRentINR;
            d["earned"] = TotalEarnedINR;
            d["spent"] = TotalSpentINR;
            var logs = new List<object>();
            for (int i = 0; i < Ledger.Count; i++) logs.Add(Ledger[i]);
            d["ledger"] = logs;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            CashINR = JsonCodec.GetFloat(d, "cash", 250f);
            BankSavingsINR = JsonCodec.GetFloat(d, "bank", 0f);
            DebtINR = JsonCodec.GetFloat(d, "debt", 0f);
            InflationMultiplier = JsonCodec.GetFloat(d, "inflation", 1f);
            MonthlyRentINR = JsonCodec.GetFloat(d, "rent", 0f);
            TotalEarnedINR = JsonCodec.GetFloat(d, "earned", 250f);
            TotalSpentINR = JsonCodec.GetFloat(d, "spent", 0f);
            Ledger.Clear();
            var list = JsonCodec.GetList(d, "ledger");
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null) Ledger.Add(list[i].ToString());
                }
            }
        }
    }
}
