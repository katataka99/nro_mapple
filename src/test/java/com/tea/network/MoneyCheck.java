package com.tea.network;

public final class MoneyCheck {
    public static void main(String[] args) {
        String[][] cases={
            {"YÊN • Xu • Lượng","Meso đỏ • Meso vàng • Kim cương"},
            {"Nhập số xu cần rút","Nhập số Meso vàng cần rút"},
            {"Cần 1.000 yên hoặc 200 xu","Cần 1.000 Meso đỏ hoặc 200 Meso vàng"},
            {"Không đủ 10k lượng","Không đủ 10k Kim cương"},
            {"Số lượng, Năng lượng, chất lượng, đứng yên, xu hướng, xuân","Số lượng, Năng lượng, chất lượng, đứng yên, xu hướng, xuân"},
            {"Nộp 641 Meso đỏ","Nộp 641 Meso đỏ"},
            {"Yên\nXu\nLượng","Meso đỏ\nMeso vàng\nKim cương"}
        };
        for(String[] row:cases)if(!row[1].equals(AbsService.moneyLabel(row[0])))throw new AssertionError(row[0]);
        System.out.println("PASS "+cases.length+" currency label and phrase checks");
    }
}
