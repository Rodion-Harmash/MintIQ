$(document).ready(function () {
    // Форма пошуку
    $('#searchForm').on('submit', function (e) {
        e.preventDefault(); // Запобігаємо стандартному відправленню форми

        var searchQuery = $('#searchQuery').val();

        $.ajax({
            url: '@Url.Action("Index", "Coins")',  // Ваш екшн у контролері
            method: 'GET',
            data: { searchQuery: searchQuery, page: 1 },  // Пошуковий запит і сторінка
            success: function (data) {
                $('#coinList').html(data);  // Оновлюємо список монет
            }
        });
    });

    // Додавання в обрані монети через AJAX
    $('.favorite-form').on('submit', function (e) {
        e.preventDefault(); // Запобігаємо стандартному відправленню форми

        var coinId = $(this).data('coin-id');  // Отримуємо ID монети

        $.ajax({
            url: '@Url.Action("AddToFavorites", "Coins")',  // Ваш екшн для додавання в обрані
            method: 'POST',
            data: { coinId: coinId },
            success: function (response) {
                // Показуємо повідомлення про успішне додавання
                alert('Монета додана в обрані!');
            }
        });
    });

    // Пагінація - завантаження нової сторінки
    function loadPage(pageNumber) {
        $.ajax({
            url: '@Url.Action("Index", "Coins")',  // Ваш екшн для пагінації
            method: 'GET',
            data: { page: pageNumber, searchQuery: $('#searchQuery').val() },  // Параметри пагінації
            success: function (data) {
                $('#coinList').html(data);  // Оновлюємо список монет
            }
        });
    }

    // Обробка натискання на пагінацію
    $(document).on('click', '.pagination a', function (e) {
        e.preventDefault();  // Запобігаємо переходу по посиланню
        var pageNumber = $(this).data('page');  // Отримуємо номер сторінки
        loadPage(pageNumber);  // Завантажуємо нову сторінку
    });
});
