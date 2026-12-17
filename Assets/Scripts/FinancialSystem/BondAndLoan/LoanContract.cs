using System;

[Serializable]
public class LoanContract
{
    public int LoanId { get; private set; }
    public double Principal { get; private set; }     // 元本
    public double InterestRate { get; private set; }  // 借入時固定金利
    public int BorrowedWave { get; private set; }
    public bool IsRepaid { get; set; }

    public LoanContract(int loanId, double principal, double interestRate, int borrowedWave)
    {
        LoanId = loanId;
        Principal = Math.Max(0.0, principal);
        InterestRate = Math.Max(0.0, interestRate);
        BorrowedWave = borrowedWave;
        IsRepaid = false;
    }

    public double GetInterestAmount() => Principal * InterestRate;
    public double GetTotalRepayment() => Principal + GetInterestAmount();
}