using System;
using System.Linq;
using Offroad;

/// <summary>Whether the check in the game that listens for cracks is fooled by chance, and what it finds. With steps of an idling engine as they were measured there. docs/results/2027-01-01-computer-echo-check.md.</summary>
internal static class CrackJudgeTests
{
    // The largest step in each of 14 windows of 0.4 s, one after the other, in 1/10000. No crack was known in any; trial/echo-steps, 1 January 2027.
    private static readonly string[] Measured =
    {
        "552 530 558 504 617 674 608 671 671 651 651 708 680 763",
        "706 764 679 551 555 555 473 470 504 509 635 666 638 672",
        "621 610 628 527 556 680 496 568 538 549 549 552 552 477",
        "452 440 474 534 563 471 462 500 502 525 429 495 507 484",
        "509 509 520 709 662 605 635 724 680 680 697 706 747 798",
        "981 981 695 695 666 629 646 728 829 759 659 722 632 578",
        "496 511 454 507 507 424 540 403 442 429 528 470 508 489",
        "706 635 613 627 650 571 698 669 669 438 656 675 633 621",
        "594 608 732 632 614 713 603 735 735 783 707 692 791 734",
        "745 681 681 683 653 640 688 777 659 644 692 559 544 697",
        "702 612 637 492 486 573 468 428 432 472 560 574 658 664",
        "668 564 598 641 641 665 681 681 704 670 670 753 759 684",
        "738 637 712 606 641 681 611 587 771 526 586 649 559 510",
        "652 532 532 490 427 462 462 484 532 404 514 528 512 601",
        "545 560 602 633 588 577 688 586 726 542 623 663 694 574",
        "731 731 722 725 725 723 746 782 645 605 607 607 588 660",
        "609 503 605 598 644 644 498 584 517 637 597 596 535 509",
        "490 635 568 595 595 516 573 654 577 542 542 652 584 605",
        "696 724 757 768 856 716 719 677 674 819 755 766 737 627",
        "764 785 756 769 769 692 699 666 653 647 613 608 646 610",
        "514 461 646 545 576 576 593 590 594 625 651 677 713 693",
        "611 580 619 566 575 576 533 665 683 671 647 647 731 601",
        "616 597 629 540 659 653 724 560 542 531 533 620 587 598",
        "510 616 621 652 549 609 534 506 459 546 635 710 672 653",
    };

    /// <summary>Two rounds one after the other, as if something had been switched in them, with a crack put in.</summary>
    /// <param name="times">So large, against what is usual while nothing is switched. 0 for none.</param>
    /// <param name="at">In which of the 7 changes of the one direction.</param>
    private static (CrackJudge Now, float Before) Judged(float[] steps, float times, params int[] at)
    {
        float Middle(Func<int, bool> which)
        {
            float[] some = steps.Where((_, i) => which(i)).OrderBy(v => v).ToArray();
            return 0.5f * (some[(some.Length - 1) / 2] + some[some.Length / 2]);
        }
        steps = (float[])steps.Clone();
        float usual = MathF.Max(Middle(i => i % 4 == 1), Middle(i => i % 4 == 3));
        foreach (int i in at) steps[4 * i] = MathF.Max(steps[4 * i], times * usual);
        var judge = new CrackJudge();
        for (int i = 0; i < CrackJudge.Windows; i++) judge.Add(i, steps[i]);
        return (judge, Middle(i => i % 2 == 0) / usual); // before 2 January both directions were thrown together
    }

    public static void Run(Action<string, bool, string> check)
    {
        float[][] rounds = Measured.Select(r => r.Split(' ').Select(v => int.Parse(v) * 1e-4f).ToArray()).ToArray();
        float[][] all = (from a in rounds from b in rounds select a.Concat(b).ToArray()).ToArray();
        int Found(float limit, float times, params int[] at) => all.Count(s => Judged(s, times, at).Now.Cracks(limit));
        int called = Found(1.3f, 0f);
        check("the ear for cracks calls none where nothing was switched", all.Length == 576 && called == 0, $"{called} of {all.Length} pairs of measured rounds, with the narrower limit of 1.3 times");
        int[] most = { 0, 2, 3, 6 }, two = { 1, 5 };
        int often = Found(1.4f, 1.5f, most), hard = Found(1.4f, 2f, two), before = all.Count(s => Judged(s, 2f, 0, 1, 2, 3, 4, 5).Before >= 1.4f);
        check("a crack in one direction only is found, also when it does not come each time", often == all.Length && hard == all.Length,
            $"1.5 times the usual step at four of seven changes: in {often} of {all.Length}; twice at two of seven: in {hard}; the middle of both directions together found twice at six of seven in {before}. A single one of seven, ten times as large, in {Found(1.4f, 10f, 4)}: that is left to the tests without the engine's own steps");
    }
}
