namespace Core
{
    // 시작 화면에서 고른 값을 전투 씬으로 넘기는 통로. 씬이 바뀌어도 static 값은 남는다.
    // 시작 화면을 거치지 않고 전투 씬만 바로 실행하면 값이 없으므로, 그때는 전투 쪽 인스펙터 값을 그대로 쓴다.
    public static class GameSession
    {
        private static EnemyDifficulty _difficulty = EnemyDifficulty.Normal;

        public static bool HasDifficulty { get; private set; }

        // 홈에서 "이어하기"를 골랐으면 전투 씬이 저장본으로 시작한다. 전투 씬이 읽은 뒤 끈다.
        public static bool ResumeBattle { get; set; }

        // 연습 화면(AI 난이도 선택)이나 연습 이어하기로 들어온 전투면 true. 개발자 치트 일부(리롤 무제한·족보 확정)는 이때만 쓸 수 있다.
        public static bool IsPractice { get; set; }

        public static EnemyDifficulty Difficulty
        {
            get => _difficulty;
            set
            {
                _difficulty = value;
                HasDifficulty = true;
            }
        }
    }
}
